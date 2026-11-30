# Monta el trailer a partir de guion.json, las tomas de tomas/, la musica y la capa grafica de HyperFrames.
# Uso: py -3.12 montar.py [--sin-graficos]
#   1. corta cada plano con exactitud de fotograma (60 fps) y los une
#   2. mezcla la musica con el sonido del juego de cada toma
#   3. superpone montaje/renders/graficos.mov (textos y pantalla final, con transparencia)
#   4. normaliza el audio a -14 LUFS y escribe salida/beyond-small_trailer_1080p60.mp4
import json, os, re, subprocess, sys, shutil

AQUI = os.path.dirname(os.path.abspath(__file__))
G = json.load(open(os.path.join(AQUI, "guion.json"), encoding="utf-8"))
FPS = G["fps"]
DUR = G["duracion"]
TMP = os.path.join(AQUI, "salida", "tmp")
SAL = os.path.join(AQUI, "salida", "beyond-small_trailer_1080p60.mp4")
MUSICA = os.path.join(AQUI, "musica", "musica_trailer.wav")
GRAF = os.path.join(AQUI, "montaje", "renders", "graficos.mov")
VOL_MUSICA = 1.0     # la musica manda
OBJETIVO_LUFS = -14.0
VOL_SFX = 0.30       # sonido del juego por defecto (cada plano puede cambiarlo con "sfx")


def ff(*a):
    r = subprocess.run(["ffmpeg", "-v", "error", "-y"] + list(a))
    if r.returncode != 0:
        sys.exit("ffmpeg fallo: " + " ".join(a))


def main():
    shutil.rmtree(TMP, ignore_errors=True)
    os.makedirs(TMP)
    planos = G["planos"]
    total = round(DUR * FPS)
    lista = []
    for i, p in enumerate(planos):
        f0 = round(p["en"] * FPS)
        f1 = round(planos[i + 1]["en"] * FPS) if i + 1 < len(planos) else total
        n = f1 - f0
        vel = p.get("vel", 1.0)
        z0, z1 = p.get("zoom", [1.0, 1.0])
        sfx = p.get("sfx", VOL_SFX)
        ent = os.path.join(AQUI, "tomas", p["toma"] + ".mp4")
        sal = os.path.join(TMP, "p%02d.mov" % i)
        dur = n / FPS
        # tpad: si la toma se acaba antes, se congela el ultimo fotograma (el plano final queda bajo la pantalla de titulo)
        vf = "setpts=(PTS-STARTPTS)/%s,fps=%d,tpad=stop_mode=clone:stop_duration=12" % (vel, FPS)
        if z0 != 1.0 or z1 != 1.0:
            # acercamiento digital suave (se renderiza a 1.25x en Unity, aguanta un poco de recorte)
            z = "(%s+(%s-%s)*n/%d)" % (z0, z1, z0, max(1, n - 1))
            vf += ",scale=w='2*trunc(1920*%s/2)':h='2*trunc(1080*%s/2)':eval=frame:flags=lanczos,crop=1920:1080" % (z, z)
        af = "atempo=%s,volume=%s,afade=t=in:d=0.03,afade=t=out:st=%.3f:d=0.05,apad" % (vel, sfx, max(0.0, dur - 0.05))
        ff("-ss", "%.4f" % p["desde"], "-t", "%.4f" % (dur * vel + 0.2), "-i", ent,
           "-vf", vf, "-af", af, "-frames:v", str(n), "-t", "%.4f" % dur,
           "-c:v", "libx264", "-preset", "fast", "-crf", "12", "-pix_fmt", "yuv420p", "-r", str(FPS),
           "-c:a", "pcm_s16le", "-ar", "48000", "-ac", "2", sal)
        lista.append(sal)
        print("%5.2f s  %-20s %3d fotogramas  %s" % (p["en"], p["toma"], n, p.get("nota", "")))
    with open(os.path.join(TMP, "lista.txt"), "w", encoding="utf-8") as f:
        for s in lista:
            f.write("file '%s'\n" % s.replace("\\", "/"))
    corte = os.path.join(TMP, "corte.mov")
    ff("-f", "concat", "-safe", "0", "-i", os.path.join(TMP, "lista.txt"), "-c", "copy", corte)

    # audio: premezcla (musica + sonido del juego), se mide y se sube/baja con una ganancia fija hasta -14 LUFS.
    # Ganancia fija y no "loudnorm" dinamico: asi se respeta el crescendo de la musica, que es la gracia.
    premezcla = os.path.join(TMP, "premezcla.wav")
    ff("-i", corte, "-i", MUSICA, "-filter_complex",
       "[1:a]volume=%s,apad[m];[0:a][m]amix=inputs=2:duration=first:normalize=0[a]" % VOL_MUSICA,
       "-map", "[a]", "-t", "%.3f" % DUR, "-c:a", "pcm_s24le", premezcla)
    r = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", premezcla, "-af", "ebur128", "-f", "null", "-"],
                       capture_output=True, text=True)
    medido = float(re.findall(r"I:\s+(-?[0-9.]+) LUFS", r.stderr)[-1])
    gan = OBJETIVO_LUFS - medido
    print("Sonoridad medida %.1f LUFS -> ganancia %+.1f dB" % (medido, gan))

    con_graf = os.path.exists(GRAF) and "--sin-graficos" not in sys.argv
    ent = ["-i", corte, "-i", premezcla]
    fc = "[1:a]volume=%.2fdB,alimiter=limit=0.84:attack=3:release=60:level=disabled,afade=t=out:st=%.2f:d=0.6[a]" % (gan, DUR - 0.6)
    if con_graf:
        ent += ["-i", GRAF]
        fc += ";[0:v][2:v]overlay=0:0:format=auto,format=yuv420p[v]"
        mapa = ["-map", "[v]"]
    else:
        mapa = ["-map", "0:v"]
    ff(*ent, "-filter_complex", fc, *mapa, "-map", "[a]", "-t", "%.3f" % DUR,
       "-c:v", "libx264", "-preset", "slow", "-crf", "16", "-profile:v", "high", "-pix_fmt", "yuv420p", "-r", str(FPS),
       "-movflags", "+faststart", "-c:a", "aac", "-b:a", "256k", "-ar", "48000", SAL)
    print("Listo:", SAL, "(con graficos)" if con_graf else "(SIN graficos)")


if __name__ == "__main__":
    main()
