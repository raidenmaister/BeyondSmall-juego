# Monta el video de gameplay largo (5 minutos) a partir de guion_gameplay.json y las tomas de ../tomas/.
# Uso: py -3.12 montar_gameplay.py [--borrador]      (--borrador: 960x540 y rapido, para revisar el montaje)
#
# El guion es una lista de escenas. Cada una:
#   toma   nombre de ../tomas/<toma>.mp4, o "@logos" (logos sobre negro) o "@final" (logo del juego)
#   desde  segundo de la toma en bruto          dur  segundos en pantalla          vel  velocidad (1 = normal)
#   trans  como se entra desde la escena anterior: "corte" (por defecto), "fundido", "negro" o "blanco"
#   td     duracion de esa transicion (las dos escenas se solapan td segundos)
#   sfx    volumen del sonido del juego de la toma (0-1)
#   rotulo ["LINEA PEQUENA", "LINEA GRANDE"] abajo a la izquierda        zoom [inicio, fin]
# La musica es una lista de pistas colocadas en el tiempo del video, con sus fundidos.
# Pasos: 1) corta cada escena con exactitud de fotograma  2) une con corte las que van seguidas (bloques)
#        3) funde los bloques entre si (xfade)  4) mezcla musica + sonido del juego a -14 LUFS.
import json, os, re, shutil, subprocess, sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)                      # Docs/Trailer
PROY = os.path.dirname(os.path.dirname(RAIZ))     # raiz del proyecto
GUION = next((x.split("=", 1)[1] for x in sys.argv if x.startswith("--guion=")), "guion_gameplay.json")
G = json.load(open(os.path.join(AQUI, GUION), encoding="utf-8"))
FPS = G["fps"]
BORRADOR = "--borrador" in sys.argv
W, H = (960, 540) if BORRADOR else (1920, 1080)
TMP = os.path.join(AQUI, "tmp_borrador" if BORRADOR else "tmp")
SAL = os.path.join(RAIZ, "salida", "beyond-small_gameplay_borrador.mp4" if BORRADOR else "beyond-small_gameplay_1080p60.mp4")
OBJETIVO_LUFS = -14.0
VOL_SFX = 0.35
CRF_INTER, PRESET_INTER = ("20", "veryfast") if BORRADOR else ("12", "fast")
CRF_FINAL, PRESET_FINAL = ("23", "veryfast") if BORRADOR else ("17", "slow")
K = H / 1080.0                                    # escala de los rotulos


def ff(*a, cwd=None):
    r = subprocess.run(["ffmpeg", "-v", "error", "-y"] + list(a), cwd=cwd or AQUI)
    if r.returncode != 0:
        sys.exit("ffmpeg fallo: " + " ".join(a)[:1500])


def esc(t):
    return t.replace("\\", "\\\\").replace(":", "\\:").replace("'", "\u2019").replace("%", "\\%").replace(",", "\\,")


def alfa(t0, t1, f=0.45):
    return "if(lt(t\\,%.2f)\\,0\\,if(lt(t\\,%.2f)\\,(t-%.2f)/%.2f\\,if(lt(t\\,%.2f)\\,1\\,if(lt(t\\,%.2f)\\,(%.2f-t)/%.2f\\,0))))" % (
        t0, t0 + f, t0, f, t1 - f, t1, t1, f)


def rotulo(e, dur):
    r = e.get("rotulo")
    if not r:
        return ""
    t0 = e.get("rotulo_en", 0.9 + e.get("td", 0.0))
    t1 = min(dur - 0.5, t0 + e.get("rotulo_dur", 3.6))
    a = alfa(t0, t1)
    x = int(96 * K)
    f = ""
    if r[0]:
        f += ",drawtext=fontfile=fuentes/Barlow-SemiBold.ttf:text='%s':fontsize=%d:fontcolor=0x9FE8BC:x=%d:y=%d:alpha='%s':shadowcolor=black@0.55:shadowx=%d:shadowy=%d" % (
            esc(r[0]), int(30 * K), x + int(4 * K), int(742 * K), a, max(1, int(2 * K)), max(1, int(2 * K)))
    f += ",drawbox=x=%d:y=%d:w=%d:h=%d:color=0x9FE8BC@0.9:t=fill:enable='between(t,%.2f,%.2f)'" % (x, int(784 * K), int(64 * K), max(2, int(4 * K)), t0 + 0.25, t1 - 0.25)
    f += ",drawtext=fontfile=fuentes/BarlowCondensed-Medium.ttf:text='%s':fontsize=%d:fontcolor=white:x=%d:y=%d:alpha='%s':shadowcolor=black@0.6:shadowx=%d:shadowy=%d" % (
        esc(r[1]), int(78 * K), x, int(798 * K), a, max(1, int(3 * K)), max(1, int(3 * K)))
    return f


def clip_toma(e, sal):
    dur = e["dur"]; n = round(dur * FPS); vel = e.get("vel", 1.0)
    z0, z1 = e.get("zoom", [1.0, 1.0])
    ent = os.path.join(RAIZ, "tomas", e["toma"] + ".mp4")
    vf = "setpts=(PTS-STARTPTS)/%s,fps=%d,tpad=stop_mode=clone:stop_duration=12" % (vel, FPS)
    if z0 != 1.0 or z1 != 1.0:
        z = "(%s+(%s-%s)*n/%d)" % (z0, z1, z0, max(1, n - 1))
        vf += ",scale=w='2*trunc(1920*%s/2)':h='2*trunc(1080*%s/2)':eval=frame:flags=lanczos,crop=1920:1080" % (z, z)
    if "eq" in e:                                   # [brillo, contraste, saturacion, gamma]
        b, c, sa, ga = e["eq"]
        vf += ",eq=brightness=%s:contrast=%s:saturation=%s:gamma=%s" % (b, c, sa, ga)
    if BORRADOR:
        vf += ",scale=%d:%d" % (W, H)
    vf += rotulo(e, dur)
    sfx = e.get("sfx", VOL_SFX)
    af = "atempo=%s,volume=%s,afade=t=in:d=0.04,afade=t=out:st=%.3f:d=0.08,apad" % (vel, sfx, max(0.0, dur - 0.08))
    ff("-ss", "%.4f" % e.get("desde", 0.0), "-t", "%.4f" % (dur * vel + 0.3), "-i", ent,
       "-vf", vf, "-af", af, "-frames:v", str(n), "-t", "%.4f" % dur,
       "-c:v", "libx264", "-preset", PRESET_INTER, "-crf", CRF_INTER, "-pix_fmt", "yuv420p", "-r", str(FPS), "-g", str(FPS),
       "-c:a", "pcm_s16le", "-ar", "48000", "-ac", "2", sal)


def clip_logos(e, sal):
    # logos del equipo y de Unity sobre negro, cada uno con su fundido
    dur = e["dur"]; n = round(dur * FPS); m = dur / 2.0
    l1 = os.path.join(PROY, "Docs", "Logo", "png", "paradox-pixel_color_1024.png")
    l2 = os.path.join(RAIZ, "montaje", "assets", "unity_logo.png")
    h1, h2 = int(430 * K), int(210 * K)
    fc = ("color=c=black:s=%dx%d:r=%d:d=%.3f[bg];"
          "[1:v]scale=-1:%d,format=rgba,fade=t=in:st=0.25:d=0.5:alpha=1,fade=t=out:st=%.2f:d=0.5:alpha=1[a];"
          "[2:v]scale=-1:%d,format=rgba,fade=t=in:st=%.2f:d=0.5:alpha=1,fade=t=out:st=%.2f:d=0.5:alpha=1[b];"
          "[bg][a]overlay=(W-w)/2:(H-h)/2:enable='lt(t,%.2f)'[x];[x][b]overlay=(W-w)/2:(H-h)/2:enable='gte(t,%.2f)',format=yuv420p[v]") % (
              W, H, FPS, dur, h1, m - 0.6, h2, m + 0.1, dur - 0.7, m, m)
    ff("-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo", "-loop", "1", "-i", l1, "-loop", "1", "-i", l2,
       "-filter_complex", fc, "-map", "[v]", "-map", "0:a", "-frames:v", str(n), "-t", "%.4f" % dur,
       "-c:v", "libx264", "-preset", PRESET_INTER, "-crf", CRF_INTER, "-pix_fmt", "yuv420p", "-r", str(FPS), "-g", str(FPS),
       "-c:a", "pcm_s16le", "-ar", "48000", "-ac", "2", sal)


def clip_final(e, sal):
    # el logo del juego sobre blanco calido, creciendo muy despacio; debajo, el del equipo
    dur = e["dur"]; n = round(dur * FPS)
    logo = os.path.join(PROY, "Docs", "Logo", "beyond-small", "beyond-small_logo_fondo-blanco.png")
    equipo = os.path.join(PROY, "Docs", "Logo", "png", "paradox-pixel_color_1024.png")
    w0 = int(1120 * K)
    fc = ("color=c=0xF6F3EC:s=%dx%d:r=%d:d=%.3f[bg];"
          "[1:v]fps=%d,scale=w='2*trunc(%d*(1+0.045*t/%.2f)/2)':h=-2:eval=frame:flags=lanczos,format=rgba,fade=t=in:st=0.5:d=0.9:alpha=1[l];"
          "[2:v]scale=-1:%d,format=rgba,fade=t=in:st=2.2:d=0.8:alpha=1[p];"
          "[bg][l]overlay=(W-w)/2:(H-h)/2-%d:eval=frame[x];[x][p]overlay=(W-w)/2:H-h-%d,"
          "drawtext=fontfile=fuentes/Barlow-SemiBold.ttf:text='%s':fontsize=%d:fontcolor=0x157F6F:x=(w-text_w)/2:y=%d:alpha='%s',"
          "fade=t=out:st=%.2f:d=0.9,format=yuv420p[v]") % (
              W, H, FPS, dur, FPS, w0, dur, int(150 * K), int(40 * K), int(60 * K),
              esc(e.get("cta", "")), int(40 * K), int(700 * K), alfa(1.8, dur, 0.6), dur - 0.9)
    ff("-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo", "-loop", "1", "-i", logo, "-loop", "1", "-i", equipo,
       "-filter_complex", fc, "-map", "[v]", "-map", "0:a", "-frames:v", str(n), "-t", "%.4f" % dur,
       "-c:v", "libx264", "-preset", PRESET_INTER, "-crf", CRF_INTER, "-pix_fmt", "yuv420p", "-r", str(FPS), "-g", str(FPS),
       "-c:a", "pcm_s16le", "-ar", "48000", "-ac", "2", sal)


def main():
    shutil.rmtree(TMP, ignore_errors=True)
    os.makedirs(TMP)
    os.makedirs(os.path.dirname(SAL), exist_ok=True)
    esc_ = [e for e in G["escenas"] if not e.get("fuera")]
    # 1) clips
    for i, e in enumerate(esc_):
        e["_clip"] = os.path.join(TMP, "c%03d.mov" % i)
        e["dur"] = round(e["dur"] * FPS) / FPS
        if e["toma"] == "@logos": clip_logos(e, e["_clip"])
        elif e["toma"] == "@final": clip_final(e, e["_clip"])
        else: clip_toma(e, e["_clip"])
    # 2) bloques (escenas unidas por corte) y tiempos
    bloques = []
    for e in esc_:
        if not bloques or e.get("trans", "corte") != "corte":
            bloques.append({"clips": [], "dur": 0.0, "trans": e.get("trans", "corte") if bloques else "corte", "td": e.get("td", 1.0) if bloques else 0.0})
        bloques[-1]["clips"].append(e); bloques[-1]["dur"] += e["dur"]
    t = 0.0
    for k, b in enumerate(bloques):
        if k > 0: t -= b["td"]
        b["en"] = t
        tt = t
        for e in b["clips"]:
            e["_en"] = tt; tt += e["dur"]
        t += b["dur"]
        b["archivo"] = os.path.join(TMP, "b%02d.mov" % k)
        lista = os.path.join(TMP, "b%02d.txt" % k)
        with open(lista, "w", encoding="utf-8") as f:
            for e in b["clips"]:
                f.write("file '%s'\n" % e["_clip"].replace("\\", "/"))
        ff("-f", "concat", "-safe", "0", "-i", lista, "-c", "copy", b["archivo"])
    total = t
    with open(os.path.join(AQUI, "tiempos_borrador.txt" if BORRADOR else "tiempos.txt"), "w", encoding="utf-8") as f:
        for e in esc_:
            f.write("%7.2f  %6.2f  %-26s %s\n" % (e["_en"], e["dur"], e["toma"], e.get("nota", "")))
        f.write("TOTAL %.2f s = %d:%05.2f\n" % (total, int(total // 60), total % 60))
    print("Duracion total: %d:%05.2f  (%d bloques, %d escenas)" % (int(total // 60), total % 60, len(bloques), len(esc_)))
    # 3) fundidos entre bloques
    nombres = {"fundido": "fade", "negro": "fadeblack", "blanco": "fadewhite"}
    ent = []
    for b in bloques: ent += ["-i", b["archivo"]]
    fc = []; v = "[0:v]"; a = "[0:a]"
    for k in range(1, len(bloques)):
        b = bloques[k]
        fc.append("%s[%d:v]xfade=transition=%s:duration=%.4f:offset=%.4f[v%d]" % (v, k, nombres.get(b["trans"], "fade"), b["td"], b["en"], k))
        fc.append("%s[%d:a]acrossfade=d=%.4f:c1=tri:c2=tri[a%d]" % (a, k, b["td"], k))
        v = "[v%d]" % k; a = "[a%d]" % k
    corte = os.path.join(TMP, "corte.mov")
    ff(*ent, "-filter_complex", ";".join(fc), "-map", v, "-map", a,
       "-c:v", "libx264", "-preset", PRESET_FINAL, "-crf", CRF_FINAL, "-profile:v", "high", "-pix_fmt", "yuv420p", "-r", str(FPS),
       "-c:a", "pcm_s16le", "-ar", "48000", "-ac", "2", corte)
    # 4) musica
    ids = {e["id"]: e for e in esc_ if "id" in e}

    def tiempo(v):
        # numero de segundos, o "@id" / "@id+2.5" / "@id-1" (inicio de esa escena en el video), o "@fin"
        if not isinstance(v, str): return float(v)
        mm = re.match(r"@(\w+)([+-][0-9.]+)?$", v)
        base = total if mm.group(1) == "fin" else ids[mm.group(1)]["_en"]
        return base + (float(mm.group(2)) if mm.group(2) else 0.0)

    for m in G["musica"]:
        m["en"] = max(0.0, tiempo(m["en"]))
        if "hasta" in m: m["dur"] = tiempo(m["hasta"]) - m["en"]
        if m.get("al_final"):                       # que la pieza acabe justo ahi: se toma su ultimo tramo
            r0 = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", os.path.join(PROY, m["archivo"])], capture_output=True, text=True)
            m["desde"] = max(0.0, float(r0.stdout.strip()) - m["dur"] - m.get("cola", 0.0))
        print("  musica %7.2f -> %7.2f  %s (desde %.1f)" % (m["en"], m["en"] + m["dur"], os.path.basename(m["archivo"]), m.get("desde", 0.0)))
    ent = []; fc = []; mez = ""
    for k, m in enumerate(G["musica"]):
        ent += ["-ss", "%.3f" % m.get("desde", 0.0), "-t", "%.3f" % m["dur"], "-i", os.path.join(PROY, m["archivo"])]
        fi, fo = m.get("fi", 1.5), m.get("fo", 2.5)
        fc.append("[%d:a]aresample=48000,aformat=channel_layouts=stereo,volume=%s,afade=t=in:d=%.2f,afade=t=out:st=%.2f:d=%.2f,adelay=%d:all=1[m%d]" % (
            k, m.get("vol", 0.8), fi, max(0.0, m["dur"] - fo), fo, int(m["en"] * 1000), k))
        mez += "[m%d]" % k
    fc.append("%samix=inputs=%d:duration=longest:normalize=0[m]" % (mez, len(G["musica"])))
    musica = os.path.join(TMP, "musica.wav")
    ff(*ent, "-filter_complex", ";".join(fc), "-map", "[m]", "-t", "%.3f" % total, "-c:a", "pcm_s24le", musica)
    premezcla = os.path.join(TMP, "premezcla.wav")
    ff("-i", corte, "-i", musica, "-filter_complex", "[1:a]apad[m];[0:a][m]amix=inputs=2:duration=first:normalize=0[a]",
       "-map", "[a]", "-t", "%.3f" % total, "-c:a", "pcm_s24le", premezcla)
    r = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", premezcla, "-af", "ebur128", "-f", "null", "-"], capture_output=True, text=True)
    medido = float(re.findall(r"I:\s+(-?[0-9.]+) LUFS", r.stderr)[-1])
    gan = OBJETIVO_LUFS - medido
    print("Sonoridad medida %.1f LUFS -> ganancia %+.1f dB" % (medido, gan))
    ff("-i", corte, "-i", premezcla, "-filter_complex",
       "[1:a]volume=%.2fdB,alimiter=limit=0.84:attack=3:release=60:level=disabled,afade=t=in:d=0.3,afade=t=out:st=%.2f:d=1.2[a]" % (gan, total - 1.2),
       "-map", "0:v", "-map", "[a]", "-t", "%.3f" % total, "-c:v", "copy", "-movflags", "+faststart", "-c:a", "aac", "-b:a", "256k", "-ar", "48000", SAL)
    print("Listo:", SAL)


if __name__ == "__main__":
    main()
