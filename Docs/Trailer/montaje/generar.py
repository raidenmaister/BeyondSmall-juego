# Genera index.html (capa grafica transparente: textos + pantalla final) a partir de ../guion.json.
# Uso: py -3.12 generar.py
#      node <repo>/.agents/skills/hyperframes/scripts/plugin-cli.mjs render --format mov -f 60 -o renders/graficos.mov
import json, random, html, os

aqui = os.path.dirname(os.path.abspath(__file__))
G = json.load(open(os.path.join(aqui, "..", "guion.json"), encoding="utf-8"))
DUR = G["duracion"]
FIN = G["final"]["en"]
VERDE = "#4dff7a"   # el verde de las baterias del juego
FONDO = "#15121e"   # fondo de la paleta de PARADOX PIXEL

clips, tl = [], []
for i, t in enumerate(G["textos"]):
    cid = "t%d" % (i + 1)
    tam = t["tam"]
    seco = t.get("seco")
    regla = t.get("regla")
    num = '<span class="num">%s</span> ' % html.escape(t["num"]) if t["num"] else ""
    num = html.escape(t.get("pre", "")) + num
    regla_html = '<div class="regla" id="%sr"><i></i><b></b><i></i></div>' % cid if regla else ""
    alto = int(tam * 1.6)
    cota = t.get("cota")   # [x, y_arriba, y_abajo] en pixeles: una cota de plano que mide al jugador
    if cota:
        cx, ca, cb = cota
        clips.append("""
      <div id="{c}k" class="clip cota" data-start="{a}" data-duration="{d}" data-track-index="{k}" data-track-kind="graphics" style="left:{x}px; top:{y}px; height:{h}px;">
        <div class="cotai" id="{c}ki"><i></i><b></b><i></i></div>
      </div>""".format(c=cid, a=t["en"], d=t["dur"], k=i + 11, x=cx, y=ca, h=cb - ca))
        tl.append('tl.fromTo("#%ski", {scaleY: 0, opacity: 0}, {scaleY: 1, opacity: 1, duration: 0.25, ease: "power3.out"}, %.2f);' % (cid, t["en"] + 0.05))
        tl.append('tl.to("#%ski", {opacity: 0, duration: 0.1, ease: "none"}, %.2f);' % (cid, t["en"] + t["dur"] - 0.11))
    clips.append("""
      <div id="{c}" class="clip tarjeta" data-start="{a}" data-duration="{d}" data-track-index="{k}" data-track-kind="graphics" style="left:{x}px; top:{y}px;">
        <div class="caja" id="{c}c">
          <div class="banda" id="{c}b" style="height:{h}px; top:{ht}px;"></div>
          {r}
          <div class="txt" id="{c}x" style="font-size:{s}px;">{n}{t}</div>
        </div>
      </div>""".format(c=cid, a=t["en"], d=t["dur"], k=i + 1, x=t["x"], y=t["y"], h=alto, ht=-alto // 2, r=regla_html, s=tam, n=num, t=html.escape(t["txt"])))
    a = t["en"]
    z = t["en"] + t["dur"]
    tl.append('gsap.set("#%sb", {skewX: -10, transformOrigin: "0%% 50%%"});' % cid)
    if seco:
        # entrada sin gracia a proposito: el chiste es que no pasa nada
        tl.append('tl.fromTo("#%sb", {scaleX: 0}, {scaleX: 1, duration: 0.22, ease: "power2.out"}, %s);' % (cid, a))
        tl.append('tl.fromTo("#%sx", {opacity: 0}, {opacity: 1, duration: 0.12, ease: "none"}, %.2f);' % (cid, a + 0.12))
    else:
        tl.append('tl.fromTo("#%sb", {scaleX: 0}, {scaleX: 1, duration: 0.14, ease: "power4.out"}, %s);' % (cid, a))
        tl.append('tl.fromTo("#%sx", {opacity: 0, scale: %s}, {opacity: 1, scale: 1, duration: 0.16, ease: "power4.out"}, %.2f);' % (cid, 3.2 if regla else 1.9, a + 0.04))
        tl.append('tl.to("#%sx", {scale: 1.04, duration: %.2f, ease: "none"}, %.2f);' % (cid, t["dur"] - 0.4, a + 0.2))
    if regla:
        tl.append('tl.fromTo("#%sr", {scaleX: 0, opacity: 0}, {scaleX: 1, opacity: 1, duration: 0.2, ease: "power3.out"}, %.2f);' % (cid, a + 0.18))
    tl.append('tl.to("#%sc", {opacity: 0, duration: 0.1, ease: "none"}, %.2f);' % (cid, z - 0.11))

# ---------------------------------------------------------------- recetas: objeto + objeto = arma (iconos del juego)
for j, r in enumerate(G.get("recetas", [])):
    rid = "r%d" % (j + 1)
    clips.append("""
      <div id="{c}" class="clip receta" data-start="{a}" data-duration="{d}" data-track-index="{k}" data-track-kind="graphics">
        <div class="rcaja" id="{c}c">
          <div class="rbanda"></div>
          <img class="rico" id="{c}a" src="assets/iconos/{ia}.png" alt="" />
          <span class="rsig" id="{c}p">+</span>
          <img class="rico" id="{c}b" src="assets/iconos/{ib}.png" alt="" />
          <span class="rsig" id="{c}e">=</span>
          <img class="rico rres" id="{c}r" src="assets/iconos/{ir}.png" alt="" />
        </div>
      </div>""".format(c=rid, a=r["en"], d=r["dur"], k=30 + j, ia=r["a"], ib=r["b"], ir=r["res"]))
    t0 = r["en"]
    tl.append('tl.fromTo("#%sa", {opacity: 0, x: -60}, {opacity: 1, x: 0, duration: 0.12, ease: "power3.out"}, %.2f);' % (rid, t0))
    tl.append('tl.fromTo("#%sp", {opacity: 0}, {opacity: 1, duration: 0.06, ease: "none"}, %.2f);' % (rid, t0 + 0.08))
    tl.append('tl.fromTo("#%sb", {opacity: 0, x: 60}, {opacity: 1, x: 0, duration: 0.12, ease: "power3.out"}, %.2f);' % (rid, t0 + 0.10))
    tl.append('tl.fromTo("#%se", {opacity: 0}, {opacity: 1, duration: 0.06, ease: "none"}, %.2f);' % (rid, t0 + 0.24))
    tl.append('tl.fromTo("#%sr", {opacity: 0, scale: 2.6}, {opacity: 1, scale: 1, duration: 0.16, ease: "power4.out"}, %.2f);' % (rid, t0 + 0.28))
    tl.append('tl.to("#%sc", {opacity: 0, duration: 0.1, ease: "none"}, %.2f);' % (rid, t0 + r["dur"] - 0.11))

# ---------------------------------------------------------------- logos del principio y fundido desde negro
L = G.get("logos")
if L:
    fin_l = L["fin"]; fund = L["fundido"]; mitad = fin_l / 2.0
    clips.append("""
      <div id="intro" class="clip" data-start="0" data-duration="{d:.2f}" data-track-index="20" data-track-kind="graphics">
        <div id="inegro"></div>
        <img id="ilogo1" src="assets/logo.png" alt="PARADOX PIXEL" />
        <img id="ilogo2" src="assets/unity_logo.png" alt="Made with Unity" />
      </div>""".format(d=fin_l + fund))
    tl += [
        'tl.fromTo("#ilogo1", {opacity: 0}, {opacity: 1, duration: 0.5, ease: "power1.inOut"}, 0.15);',
        'tl.to("#ilogo1", {opacity: 0, duration: 0.45, ease: "power1.inOut"}, %.2f);' % (mitad - 0.55),
        'tl.fromTo("#ilogo2", {opacity: 0}, {opacity: 1, duration: 0.5, ease: "power1.inOut"}, %.2f);' % (mitad + 0.0),
        'tl.to("#ilogo2", {opacity: 0, duration: 0.45, ease: "power1.inOut"}, %.2f);' % (fin_l - 0.6),
        'tl.fromTo("#inegro", {opacity: 1}, {opacity: 0, duration: %.2f, ease: "power1.inOut"}, %.2f);' % (fund - 0.02, fin_l),
    ]

# ---------------------------------------------------------------- pantalla final
rnd = random.Random(7)
motas = []
durf = DUR - FIN
for k in range(26):
    x, y, r = rnd.randint(40, 1880), rnd.randint(60, 1040), rnd.choice([4, 5, 6, 8, 10])
    motas.append('<i class="mota" id="m%d" style="left:%dpx; top:%dpx; width:%dpx; height:%dpx;"></i>' % (k, x, y, r, r))
    tl.append('tl.fromTo("#m%d", {y: 0, x: 0, opacity: 0}, {y: %d, x: %d, opacity: %s, duration: %.2f, ease: "none"}, %.2f);'
              % (k, -rnd.randint(40, 150), rnd.randint(-40, 40), rnd.choice([0.25, 0.4, 0.6]), durf - 0.1, FIN + 0.05))
clips.append("""
      <div id="final" class="clip" data-start="{a}" data-duration="{d:.2f}" data-track-index="9" data-track-kind="graphics">
        <div id="ffondo"></div>
        <div id="fglow"></div>
        {m}
        <div id="ftitulo"><div id="fbeyond">BEYOND</div><div id="fsmall">small</div></div>
        <div id="fcta">{cta}</div>
        <img id="flogo" src="assets/logo.png" alt="PARADOX PIXEL" />
        <div id="fflash"></div>
      </div>""".format(a=FIN, d=durf, m="".join(motas), cta=html.escape(G["cta"])))
tl += [
    'tl.fromTo("#fbeyond", {scale: 2.4, opacity: 0}, {scale: 1, opacity: 1, duration: 0.14, ease: "power4.out"}, %s);' % FIN,
    'tl.fromTo("#fflash", {opacity: 0.85}, {opacity: 0, duration: 0.5, ease: "power2.out"}, %s);' % FIN,
    'tl.fromTo("#fglow", {scale: 0.6, opacity: 0}, {scale: 1.15, opacity: 1, duration: %.2f, ease: "power2.out"}, %s);' % (durf - 0.1, FIN),
    'tl.to("#fbeyond", {scale: 1.035, duration: %.2f, ease: "none"}, %.2f);' % (durf - 0.3, FIN + 0.2),
    'tl.fromTo("#fsmall", {opacity: 0, y: -14}, {opacity: 1, y: 0, duration: 0.18, ease: "power3.out"}, %.2f);' % (FIN + 0.62),
    'tl.fromTo("#fcta", {opacity: 0, y: 30}, {opacity: 1, y: 0, duration: 0.3, ease: "power3.out"}, %.2f);' % (FIN + 1.35),
    'tl.fromTo("#flogo", {opacity: 0, scale: 0.9}, {opacity: 1, scale: 1, duration: 0.35, ease: "power3.out"}, %.2f);' % (FIN + 1.75),
]

CSS = """
      * { margin: 0; padding: 0; box-sizing: border-box; }
      html, body { margin: 0; width: 1920px; height: 1080px; overflow: hidden; background: transparent; }
      #root { position: relative; width: 1920px; height: 1080px; font-family: "Archivo Black", sans-serif; color: #fff; }
      .tarjeta { position: absolute; width: 0; height: 0; }
      .caja { position: absolute; left: 0; top: 0; width: 0; height: 0; display: flex; align-items: center; justify-content: center; }
      .txt { position: relative; white-space: nowrap; line-height: 1; letter-spacing: -0.01em; text-shadow: 0 0.045em 0 rgba(0,0,0,0.55), 0 0 0.35em rgba(0,0,0,0.45); }
      .num { color: VERDE; }
      .banda { position: absolute; left: -1300px; width: 2600px; background: rgba(21,18,30,0.80); }
      .regla { position: absolute; top: -96px; left: -400px; width: 800px; display: flex; align-items: center; }
      .regla b { flex: 1; height: 6px; background: VERDE; }
      .regla i { width: 6px; height: 34px; background: VERDE; }
      #final { position: absolute; left: 0; top: 0; width: 1920px; height: 1080px; }
      #ffondo { position: absolute; inset: 0; background: FONDO; }
      #fglow { position: absolute; left: 260px; top: -160px; width: 1400px; height: 1400px; border-radius: 50%; background: radial-gradient(closest-side, rgba(77,255,122,0.26), rgba(77,255,122,0.07) 55%, rgba(77,255,122,0) 100%); }
      .mota { position: absolute; border-radius: 50%; background: VERDE; }
      #ftitulo { position: absolute; left: 0; right: 0; top: 150px; text-align: center; }
      #fbeyond { font-size: 300px; line-height: 0.9; letter-spacing: -0.02em; text-shadow: 0 14px 0 rgba(0,0,0,0.5); }
      #fsmall { margin-top: 26px; font-size: 62px; color: VERDE; letter-spacing: 0.9em; padding-left: 0.9em; }
      #fcta { position: absolute; left: 0; right: 0; top: 600px; text-align: center; font-size: 78px; letter-spacing: 0.03em; }
      #flogo { position: absolute; left: 820px; top: 730px; width: 280px; height: 280px; object-fit: contain; }
      .receta { position: absolute; left: 0; top: 0; width: 1920px; height: 1080px; }
      .rcaja { position: absolute; left: 0; top: 70px; width: 1920px; height: 210px; display: flex; align-items: center; justify-content: center; gap: 34px; }
      .rbanda { position: absolute; left: 430px; top: 0; width: 1060px; height: 210px; background: rgba(21,18,30,0.80); transform: skewX(-10deg); }
      .rico { position: relative; width: 170px; height: 150px; object-fit: contain; filter: drop-shadow(0 6px 0 rgba(0,0,0,0.45)); }
      .rres { width: 230px; height: 180px; }
      .rsig { position: relative; font-size: 110px; line-height: 1; color: VERDE; text-shadow: 0 6px 0 rgba(0,0,0,0.5); }
      .cota { position: absolute; width: 0; }
      .cotai { position: absolute; left: -20px; top: 0; width: 40px; height: 100%; display: flex; flex-direction: column; align-items: center; transform-origin: 50% 100%; }
      .cotai b { flex: 1; width: 6px; background: VERDE; }
      .cotai i { width: 40px; height: 6px; background: VERDE; }
      #intro { position: absolute; left: 0; top: 0; width: 1920px; height: 1080px; }
      #inegro { position: absolute; inset: 0; background: #000; }
      #ilogo1 { position: absolute; left: 710px; top: 290px; width: 500px; height: 500px; object-fit: contain; }
      #ilogo2 { position: absolute; left: 480px; top: 300px; width: 960px; height: 480px; object-fit: contain; }
      #fflash { position: absolute; inset: 0; background: #eafff0; }
""".replace("VERDE", VERDE).replace("FONDO", FONDO)

doc = """<!doctype html>
<html lang="es">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=1920, height=1080" />
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>%s    </style>
  </head>
  <body>
    <div id="root" data-composition-id="main" data-start="0" data-duration="%s" data-width="1920" data-height="1080" data-fps="60">%s
    </div>
    <script>
      const tl = gsap.timeline({ paused: true });
%s
      window.__timelines["main"] = tl;
      tl.seek(0);
    </script>
  </body>
</html>
""" % (CSS, DUR, "".join(clips), "\n".join("      " + x for x in tl))
open(os.path.join(aqui, "index.html"), "w", encoding="utf-8").write(doc)
print("index.html generado:", len(G["textos"]), "textos, final en", FIN)
