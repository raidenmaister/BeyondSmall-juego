"""Compone la portada "la huida" de Beyond Small (vista de perfil).

Render base de Unity (Herramientas > Portada > Montar y fotografiar) + la luz verde que sale de la maquina
(borde derecho) y alcanza los dedos del nino + motas congeladas en el aire + logo.

Uso:  py -3.12 Docs/Portada/componer_huida.py
Lee huida_base.png y huida_base_datos.json (donde caen la mano, la cabeza y los pies en la imagen).
Requiere Pillow y numpy.
"""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

AQUI = Path(__file__).resolve().parent
RAIZ = AQUI.parents[1]
BASE = AQUI / "huida_base.png"
DATOS = json.loads((AQUI / "huida_base_datos.json").read_text())
LOGO = RAIZ / "Assets/Menu/Sprites/Logo.png"
SALIDA = AQUI / "BeyondSmall_portada_huida_4k.png"

W, H = 2160, 3840
VERDE = np.array([0.30, 1.0, 0.58], dtype=np.float32)
rng = np.random.default_rng(4)


def a_float(im):
    return np.asarray(im.convert("RGB"), dtype=np.float32) / 255.0


def a_imagen(a):
    return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))


def pantalla(a, b):
    return 1 - (1 - a) * (1 - b)


def difuminar(m, radio):
    im = Image.fromarray((np.clip(m, 0, 1) * 255).astype(np.uint8))
    return np.asarray(im.filter(ImageFilter.GaussianBlur(radio)), dtype=np.float32) / 255.0


def suave(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


base = Image.open(BASE).convert("RGB")
if base.size != (W, H):
    base = base.resize((W, H), Image.LANCZOS)
img = a_float(base)

mano = np.array([DATOS["mano"][0] * W, DATOS["mano"][1] * H], dtype=np.float32)
pies_y = DATOS["pies"][1] * H
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
u, v = xx / W, yy / H

# --- etalonaje: noche azul verdosa, mas contraste
img = img * img * (3 - 2 * img) * 0.55 + img * 0.45
img = img * np.array([0.94, 1.0, 1.06], dtype=np.float32)

# --- la maquina (borde derecho): su panel palido pasa a ser la puerta encendida, verde
lum = img.mean(axis=2)
panel = suave(u, 0.845, 0.875) * suave(lum, 0.30, 0.55) * (1 - suave(v, 0.535, 0.56))
panel = difuminar(panel, 4)
puerta = np.clip(0.55 + 0.45 * lum, 0, 1)[..., None] * VERDE * 1.05
img = img * (1 - panel[..., None]) + puerta * panel[..., None]
# el canto de la puerta, casi blanco
canto = np.exp(-((u - 0.868) / 0.006) ** 2) * (1 - suave(v, 0.52, 0.55)) * suave(v, -0.02, 0.05)
img = pantalla(img, canto[..., None] * np.array([0.8, 1.0, 0.88], dtype=np.float32))

# --- el foco esta en el nino: se oscurece lo que queda lejos de el
d = np.sqrt(((xx - mano[0] + W * 0.12) / (W * 0.70)) ** 2 + ((yy - mano[1]) / (H * 0.52)) ** 2)
img = img * (1 - np.clip((d - 0.30) / 0.95, 0, 1) ** 1.3 * 0.5)[..., None]

# --- el haz: sale de la puerta y se abre hacia la izquierda, pasando por la mano y banando al nino
origen = np.array([W * 0.875, H * 0.36], dtype=np.float32)
eje = mano - origen
eje_u = eje / np.linalg.norm(eje)
largo = float(np.linalg.norm(eje))
px, py = xx - origen[0], yy - origen[1]
t = (px * eje_u[0] + py * eje_u[1]) / largo                 # 0 en la puerta, 1 en la mano, >1 mas alla
lado = px * -eje_u[1] + py * eje_u[0]
ancho = W * 0.035 + np.clip(t, 0, 6) * W * 0.16
cono = np.exp(-(lado / ancho) ** 2) * suave(t, -0.05, 0.15) * np.exp(-np.clip(t, 0, 8) * 0.42)
ang = np.arctan2(lado, np.maximum(px * eje_u[0] + py * eje_u[1], 1.0))
vetas = np.zeros_like(cono)
for _ in range(14):
    a0 = rng.uniform(-0.75, 0.75)
    vetas += np.exp(-((ang - a0) / rng.uniform(0.012, 0.05)) ** 2) * rng.uniform(0.35, 1.0)
cono = cono * (0.5 + 0.5 * np.clip(vetas, 0, 1.5))
# un segundo abanico mas ancho que sube (como humo iluminado)
cono2 = np.exp(-((lado + largo * 0.9 * np.clip(t, 0, 5)) / (ancho * 1.6)) ** 2) * suave(t, 0.0, 0.3) * np.exp(-np.clip(t, 0, 8) * 0.55) * 0.5
haz = difuminar(np.clip(cono + cono2, 0, 1), 14)
haz = haz * (1 - suave(u, 0.875, 0.90))                      # no encima de la maquina
img = pantalla(img, haz[..., None] * VERDE * 0.8)

# --- resplandor alrededor de la puerta
rp = np.sqrt(((xx - W * 0.87) / (W * 0.42)) ** 2 + ((yy - H * 0.30) / (H * 0.30)) ** 2)
img = pantalla(img, (np.exp(-rp ** 2 * 2.4) * 0.38)[..., None] * VERDE)

# --- el contacto: la punta de los dedos toca la luz
toque = mano + eje_u * -W * 0.012
rm = np.sqrt((xx - toque[0]) ** 2 + (yy - toque[1]) ** 2)
img = pantalla(img, (np.exp(-(rm / (W * 0.035)) ** 2) * 0.8 + np.exp(-(rm / (W * 0.13)) ** 2) * 0.2)[..., None] * VERDE)
nucleo = np.exp(-(rm / (W * 0.008)) ** 2)
cruz = np.exp(-np.abs(yy - toque[1]) / 4.5) * np.exp(-np.abs(xx - toque[0]) / (W * 0.065)) \
     + np.exp(-np.abs(xx - toque[0]) / 4.5) * np.exp(-np.abs(yy - toque[1]) / (W * 0.045)) * 0.7
img = pantalla(img, np.clip(nucleo + cruz * 0.8, 0, 1)[..., None] * np.array([0.85, 1.0, 0.9], dtype=np.float32))

# --- motas detenidas en el aire: dentro del haz y, mas sueltas, por toda la escena (el instante congelado)
capa = Image.new("L", (W, H), 0)
dib = ImageDraw.Draw(capa)
for _ in range(650):
    tt = abs(rng.normal(0, 1.5)) + rng.uniform(0, 0.4)
    x = origen[0] + eje_u[0] * largo * tt + rng.normal(0, 1) * (W * 0.03 + tt * W * 0.13)
    y = origen[1] + eje_u[1] * largo * tt + rng.normal(0, 1) * (W * 0.03 + tt * W * 0.16) - tt * W * 0.05
    if x > W * 0.87:
        continue
    r = rng.uniform(1.5, 6.0) * (1.8 if rng.random() < 0.07 else 1.0)
    b = int(rng.uniform(80, 255) * np.exp(-tt * 0.28))
    dib.ellipse([x - r, y - r, x + r, y + r], fill=b)
for _ in range(260):
    x, y = rng.uniform(0, W * 0.86), rng.uniform(0, H * 0.78)
    r = rng.uniform(1.2, 4.0)
    dib.ellipse([x - r, y - r, x + r, y + r], fill=int(rng.uniform(40, 150)))
motas = np.asarray(capa, dtype=np.float32) / 255.0
aura = np.asarray(capa.filter(ImageFilter.GaussianBlur(9)), dtype=np.float32) / 255.0
img = pantalla(img, np.clip(motas * 0.9 + aura * 1.3, 0, 1)[..., None] * np.array([0.62, 1.0, 0.72], dtype=np.float32))

# --- resplandor de lo brillante
brillo = np.clip((img - 0.55) / 0.45, 0, 1) ** 1.5
for radio, fuerza in ((28, 0.34), (110, 0.28)):
    img = pantalla(img, a_float(a_imagen(brillo).filter(ImageFilter.GaussianBlur(radio))) * fuerza)

# --- el suelo recibe la luz: un charco verde bajo el nino que se apaga hacia abajo
suelo = np.exp(-((yy - pies_y - H * 0.02) / (H * 0.035)) ** 2) * np.exp(-((xx - mano[0] + W * 0.10) / (W * 0.42)) ** 2)
img = pantalla(img, suelo[..., None] * VERDE * 0.22)

# --- franja de abajo hacia negro para el logo, y vineta
abajo = 1 - suave(v, 0.80, 0.93) * 0.9
arriba = 1 - np.clip((0.06 - v) / 0.06, 0, 1) ** 1.4 * 0.45
izq = 1 - np.clip((0.10 - u) / 0.10, 0, 1) ** 1.5 * 0.5
img = img * (abajo * arriba * izq)[..., None]
img = img + rng.normal(0, 0.011, (H, W, 1)).astype(np.float32)

portada = a_imagen(img).convert("RGBA")

# --- logo
logo = Image.open(LOGO).convert("RGBA")
ancho_logo = int(W * 0.66)
logo = logo.resize((ancho_logo, round(logo.height * ancho_logo / logo.width)), Image.LANCZOS)
x = (W - logo.width) // 2
y = int(H * 0.858)
alfa = logo.split()[3]
sombra = Image.new("RGBA", portada.size, (0, 0, 0, 0))
negro = Image.new("RGBA", logo.size, (0, 0, 0, 255)); negro.putalpha(alfa.point(lambda p: int(p * 0.85)))
sombra.alpha_composite(negro, (x, y + 10))
portada = Image.alpha_composite(portada, sombra.filter(ImageFilter.GaussianBlur(28)))
luz = Image.new("RGBA", portada.size, (0, 0, 0, 0))
tinta = Image.new("RGBA", logo.size, (70, 220, 200, 255)); tinta.putalpha(alfa.point(lambda p: int(p * 0.3)))
luz.alpha_composite(tinta, (x, y))
portada = Image.alpha_composite(portada, luz.filter(ImageFilter.GaussianBlur(60)))
portada.alpha_composite(logo, (x, y))

portada.convert("RGB").save(SALIDA, optimize=True)
portada.convert("RGB").resize((W // 3, H // 3), Image.LANCZOS).save(AQUI / "BeyondSmall_portada_huida_vista.jpg", quality=90)
print("portada:", SALIDA)
