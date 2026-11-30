# Recorta "Hall of the Mountain King" (Kevin MacLeod, CC-BY 4.0) a la estructura del trailer.
# Uso: py -3.12 editar_musica.py   -> musica_trailer.wav + tiempos.json (pulsos y secciones en tiempo del trailer)
# Todos los cortes van en limites de frase (16 pulsos) y de tonica a tonica o de tonica a dominante.
import json, numpy as np, soundfile as sf
y, sr = sf.read("descarga/original.wav")
pulsos = np.array(json.load(open("pulsos_original.json")))
ADEL = 0.015   # los cortes van 15 ms antes del pulso para no morder el ataque
XF = 0.020     # fundido cruzado en cada empalme
INTRO = 4.60   # silencio inicial: los logos (equipo y Unity) van antes de que entre la musica
CABEZA = 0.20  # silencio inicial de la grabacion que se recorta (la primera nota cae casi en 0)
PAUSA = 1.70   # silencio anadido tras la coda (ya apagada del todo): hueco para el chiste de la fogata
# (nombre, inicio_orig, fin_orig, ganancia_dB_inicio, ganancia_dB_fin)
TRAMOS = [
    ("A_cabina",      CABEZA,   9.40,  11.0, 11.0),   # frase 1: pizzicato diminuto, sales de la cabina
    ("A_mundo",        9.40,   18.29,  11.0, 10.0),   # frase 2: el mundo te mira
    ("B_armas",       70.38,   85.17,   7.0,  5.0),   # estrofa 2, dominante (x2): fabricar armas en el inventario y usarlas
    ("B_escenarios",  85.17,   97.91,   5.0,  2.5),   # estrofa 2, vuelta al tema (x2): los 4 escenarios
    ("C_colosos",     97.91,  109.30,   0.5,  0.0),   # estrofa 3, tutti (x2): los 4 colosos
    ("C_hecatombe",  119.97,  129.93,   0.0,  0.0),   # estrofa 3, ultima vuelta (x2): la hecatombe
    ("D_coda",       129.93,  142.95,   0.0,  0.0),   # coda entera, con su cola natural hasta el silencio
]
salida = np.zeros((0, 2)); secciones = []; mapa = []
for i, (nom, a, b, g0, g1) in enumerate(TRAMOS):
    a2 = max(0.0, a - ADEL) if i else a
    b2 = b - ADEL if i < len(TRAMOS) - 1 else b
    seg = y[int(a2 * sr):int(b2 * sr)].copy()
    g = 10 ** (np.linspace(g0, g1, len(seg)) / 20)
    seg *= g[:, None]
    n = int(XF * sr)
    if len(salida):
        f = np.linspace(0, 1, n)[:, None]
        salida[-n:] = salida[-n:] * (1 - f) + seg[:n] * f
        t0 = len(salida) / sr - XF
        salida = np.vstack([salida, seg[n:]])
    else:
        t0 = 0.0
        salida = seg
    secciones.append({"nombre": nom, "inicio": round(INTRO + t0 + (a - a2), 3)})
    mapa.append((a, b, INTRO + t0 + (a - a2) - a))
# la cola de la coda se apaga del todo (sin restos) y luego silencio de verdad
n = int(0.5 * sr); salida[-n:] *= np.linspace(1, 0, n)[:, None] ** 2
salida = np.vstack([salida, np.zeros((int(PAUSA * sr), 2))])
# acorde final SOLO (sin el redoble previo, que tras un silencio sonaba a resto de la musica anterior):
# se busca su ataque a partir de 143.30 y se entra 12 ms antes
m = np.abs(y.mean(axis=1)); i0 = int(143.30 * sr); v = 400
env = np.array([m[k:k + v].max() for k in range(i0, int(143.70 * sr), v)])
ataque = i0 + int(np.argmax(env > 0.5 * env.max())) * v - int(0.012 * sr)
ac = y[ataque:int(147.6 * sr)].copy()
k = int(0.008 * sr); ac[:k] *= np.linspace(0, 1, k)[:, None]
k = int(0.8 * sr); ac[-k:] *= np.linspace(1, 0, k)[:, None] ** 2
t_acorde = INTRO + len(salida) / sr + 0.012
salida = np.vstack([salida, ac])
secciones.append({"nombre": "silencio", "inicio": round(t_acorde - 0.012 - PAUSA - 0.95, 3)})
secciones.append({"nombre": "E_acorde", "inicio": round(t_acorde, 3)})
pico = np.abs(salida).max()
if pico > 0.97: salida *= 0.97 / pico
salida = np.vstack([np.zeros((int(INTRO * sr), 2)), salida])
sf.write("musica_trailer.wav", salida, sr, subtype="PCM_24")
bt = []
for p in pulsos:
    for a, b, d in mapa:
        if a - 0.01 <= p < b - 0.01: bt.append(round(float(p + d), 3)); break
dur = len(salida) / sr
for k, s in enumerate(secciones): s["fin"] = secciones[k + 1]["inicio"] if k + 1 < len(secciones) else round(dur, 3)
json.dump({"duracion": round(dur, 3), "intro": INTRO, "acorde": round(t_acorde, 3), "secciones": secciones, "pulsos": bt}, open("tiempos.json", "w"), indent=1)
print("dur", round(dur, 2), "pico", round(float(pico), 3), "ataque acorde orig", round(ataque / sr, 3))
for s in secciones: print(s)
# compases (cada 4 pulsos) por seccion, para colocar los cortes
for s in secciones:
    b = [x for x in bt if s["inicio"] - 0.02 <= x < s["fin"] - 0.02]
    print(s["nombre"], [b[i] for i in range(0, len(b), 4)])
