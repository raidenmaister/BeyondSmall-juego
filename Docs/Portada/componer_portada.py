"""Compone la portada de Beyond Small: render base del juego (2160x3840) + resplandor + logo.

Uso:  py -3.12 Docs/Portada/componer_portada.py [render_base.png]
El render base sale de Unity (camara baja detras del nino, frente a la cabina encendida, de noche).
Requiere Pillow y numpy.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

RAIZ = Path(__file__).resolve().parents[2]
BASE = Path(sys.argv[1]) if len(sys.argv) > 1 else RAIZ / "Docs/Portada/portada_base.png"
LOGO = RAIZ / "Assets/Menu/Sprites/Logo.png"
SALIDA = RAIZ / "Docs/Portada/BeyondSmall_portada_4k.png"

W, H = 2160, 3840


def a_float(im):
    return np.asarray(im.convert("RGB"), dtype=np.float32) / 255.0


def a_imagen(a):
    return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))


def pantalla(a, b):
    """Mezcla 'screen': aclara sin quemar."""
    return 1 - (1 - a) * (1 - b)


base = Image.open(BASE).convert("RGB")
if base.size != (W, H):
    base = base.resize((W, H), Image.LANCZOS)
img = a_float(base)

# --- contraste suave y negros un poco azulados (curva en S ligera)
img = np.clip(img, 0, 1)
img = img * img * (3 - 2 * img) * 0.55 + img * 0.45
img = img * np.array([0.96, 1.0, 1.04], dtype=np.float32) + np.array([0.004, 0.008, 0.016], dtype=np.float32)

# --- resplandor de la cabina: lo brillante se desborda (dos radios)
brillo = np.clip((img - 0.42) / 0.58, 0, 1) ** 1.6
for radio, fuerza in ((38, 0.55), (150, 0.5)):
    b = a_float(a_imagen(brillo).filter(ImageFilter.GaussianBlur(radio)))
    img = pantalla(img, b * fuerza)

# --- neblina verde que baja de la cabina hasta el suelo (une la cabina con el nino)
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
u, v = xx / W, yy / H
halo = np.exp(-(((u - 0.5) / 0.42) ** 2 + ((v - 0.60) / 0.20) ** 2))
img = pantalla(img, halo[..., None] * np.array([0.03, 0.10, 0.06], dtype=np.float32))

# --- vineta: oscurece esquinas y, sobre todo, la franja de abajo donde va el logo
r = np.sqrt(((u - 0.5) / 0.78) ** 2 + ((v - 0.46) / 0.74) ** 2)
vin = 1 - np.clip((r - 0.62) / 0.75, 0, 1) ** 1.5 * 0.75
abajo = 1 - np.clip((v - 0.76) / 0.24, 0, 1) ** 1.2 * 0.55
arriba = 1 - np.clip((0.10 - v) / 0.10, 0, 1) ** 1.5 * 0.45
img = img * (vin * abajo * arriba)[..., None]

# --- grano fino (quita el aspecto de render limpio)
rng = np.random.default_rng(7)
img = img + rng.normal(0, 0.012, (H, W, 1)).astype(np.float32)

portada = a_imagen(img).convert("RGBA")

# --- logo: centrado en la franja de abajo, con una sombra suave para separarlo del suelo
logo = Image.open(LOGO).convert("RGBA")
ancho_logo = int(W * 0.66)
logo = logo.resize((ancho_logo, round(logo.height * ancho_logo / logo.width)), Image.LANCZOS)
x = (W - logo.width) // 2
y = int(H * 0.835)

sombra = Image.new("RGBA", portada.size, (0, 0, 0, 0))
alfa = logo.split()[3]
negro = Image.new("RGBA", logo.size, (0, 0, 0, 255))
negro.putalpha(alfa.point(lambda p: int(p * 0.8)))
sombra.alpha_composite(negro, (x, y + 10))
sombra = sombra.filter(ImageFilter.GaussianBlur(26))
portada = Image.alpha_composite(portada, sombra)

# brillo turquesa muy tenue detras del logo (el acento de la marca)
luz = Image.new("RGBA", portada.size, (0, 0, 0, 0))
tinta = Image.new("RGBA", logo.size, (70, 220, 200, 255))
tinta.putalpha(alfa.point(lambda p: int(p * 0.35)))
luz.alpha_composite(tinta, (x, y))
luz = luz.filter(ImageFilter.GaussianBlur(60))
portada = Image.alpha_composite(portada, luz)

portada.alpha_composite(logo, (x, y))

SALIDA.parent.mkdir(parents=True, exist_ok=True)
portada.convert("RGB").save(SALIDA, optimize=True)
portada.convert("RGB").resize((W // 3, H // 3), Image.LANCZOS).save(SALIDA.with_name("BeyondSmall_portada_vista.jpg"), quality=90)
print("portada:", SALIDA, portada.size)
