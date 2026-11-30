"""
Logo de PARADOX PIXEL - version minimalista.

Redibujado en vectorial sobre el logo original (logo.jpg, 1080x1080): mismos elementos
(hexagono, dragon enroscado en el cubo, placas de PARADOX y PIXEL, circuitos y particulas)
pero con colores planos, menos saturados, sin brillos ni ruido.

Genera, desde una sola geometria:
  svg/     color (fondo oscuro y transparente), una tinta (negro, blanco, lila), isotipos
  png/     los mismos en 512, 1024 y 2048 px
  imprenta/ TIFF CMYK 300 ppp (perfil SWOP) + PDF vectorial
  favicon.ico y hoja_de_marca.png

Uso:  py -3.12 generar_logo.py
Requiere: resvg-py, Pillow; Inkscape (PDF) e ImageMagick (CMYK) instalados en Program Files.
"""
import io
import math
import os
import subprocess

import resvg_py
from PIL import Image, ImageDraw, ImageFont

AQUI = os.path.dirname(os.path.abspath(__file__))
INKSCAPE = r"C:\Program Files\Inkscape\bin\inkscape.com"
MAGICK = next((os.path.join(r"C:\Program Files", d, "magick.exe")
               for d in sorted(os.listdir(r"C:\Program Files")) if d.startswith("ImageMagick")), None)
PERFIL_CMYK = r"C:\Windows\System32\spool\drivers\color\RSWOP.icm"

# ---------------------------------------------------------------- paleta
# Version suave de los neones del original
COLOR = {
    "fondo":   "#15121e",
    "panel":   "#211b31",
    "cian":    "#6ccfe3",
    "rosa":    "#ef8ac0",
    "lila":    "#b597e9",
    "lila_os": "#8166c6",
    "ala":     "#e3a3cf",
    "ojo":     "#9beff5",
    "blanco":  "#f6f1ff",
    "cubo_a":  "#a9e3ee",   # cara de arriba
    "cubo_i":  "#cdb5f1",   # cara izquierda
    "cubo_d":  "#9a82da",   # cara derecha
    "arista":  "#f1fbff",
    "menta":   "#bdf0bf",
    "verde":   "#7fd6a6",
    "circuito": "#2e586a",
}
# Valores CMYK de referencia para la imprenta (aprox. de la paleta anterior)
CMYK = {
    "fondo": (80, 80, 45, 70), "panel": (75, 78, 35, 55), "cian": (52, 0, 10, 0),
    "rosa": (0, 55, 0, 0), "lila": (30, 42, 0, 0), "lila_os": (55, 62, 0, 0),
    "ala": (5, 40, 0, 0), "menta": (25, 0, 32, 0), "verde": (48, 0, 38, 0),
}

HUECO = 7  # separacion (px en el lienzo de 1080) entre piezas: en una tinta se ve como linea de papel


# ---------------------------------------------------------------- utilidades de geometria
def pts(lista):
    return " ".join(f"{x:.1f},{y:.1f}" for x, y in lista)


def poly(lista, col):
    return ("poly", lista, col)


def linea(p0, p1, ancho, col):
    return ("line", (p0, p1), ancho, col)


def rect(x, y, w, h, col):
    return ("rect", (x, y, w, h), col)


def hexagono(cx, cy, r):
    return [(cx + r * math.cos(math.radians(a)), cy + r * math.sin(math.radians(a)))
            for a in (-90, -30, 30, 90, 150, 210)]


def chaflan(x0, y0, x1, y1, c):
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c),
            (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


# ---------------------------------------------------------------- letras (pixel, 7x13 celdas)
GLIFOS = {
    "P": ["######.", "#######", "##...##", "##...##", "##...##", "#######", "######.",
          "##.....", "##.....", "##.....", "##.....", "##.....", "##....."],
    "A": [".#####.", "#######", "##...##", "##...##", "##...##", "##...##", "#######",
          "#######", "##...##", "##...##", "##...##", "##...##", "##...##"],
    "R": ["######.", "#######", "##...##", "##...##", "##...##", "#######", "######.",
          "##.##..", "##..##.", "##...##", "##...##", "##...##", "##...##"],
    "D": ["######.", "#######", "##...##", "##...##", "##...##", "##...##", "##...##",
          "##...##", "##...##", "##...##", "##...##", "#######", "######."],
    "O": [".#####.", "#######", "##...##", "##...##", "##...##", "##...##", "##...##",
          "##...##", "##...##", "##...##", "##...##", "#######", ".#####."],
    "X": ["##...##", "##...##", "##...##", ".##.##.", ".##.##.", "..###..", "..###..",
          "..###..", ".##.##.", ".##.##.", "##...##", "##...##", "##...##"],
    "I": ["#######", "#######", "..###..", "..###..", "..###..", "..###..", "..###..",
          "..###..", "..###..", "..###..", "..###..", "#######", "#######"],
    "E": ["#######", "#######", "##.....", "##.....", "##.....", "######.", "######.",
          "##.....", "##.....", "##.....", "##.....", "#######", "#######"],
    "L": ["##.....", "##.....", "##.....", "##.....", "##.....", "##.....", "##.....",
          "##.....", "##.....", "##.....", "##.....", "#######", "#######"],
}


def texto(palabra, x0, y0, cw, ch, sep, col):
    """Letras como un unico trazado de rectangulos (sin costuras entre filas)."""
    out = []
    x = x0
    for letra in palabra:
        g = GLIFOS[letra]
        for fila, s in enumerate(g):
            c = 0
            while c < len(s):
                if s[c] == "#":
                    c1 = c
                    while c1 < len(s) and s[c1] == "#":
                        c1 += 1
                    out.append((x + c * cw, y0 + fila * ch, (c1 - c) * cw, ch))
                    c = c1
                else:
                    c += 1
        x += 7 * cw + sep
    return [("rects", out, col)]


# ---------------------------------------------------------------- el logo
CX, CY = 541, 545
HEX = hexagono(CX, CY, 300)

# cubo isometrico
C_TOP, C_IZQ, C_DER, C_CEN = (541, 575), (423, 625), (659, 625), (541, 675)
C_BI, C_BD, C_BAJO = (423, 742), (659, 742), (541, 792)


def capas(con_texto=True):
    """Lista de capas de abajo a arriba. Cada capa: (nombre, formas, detalles).
    'formas' son el relleno de la pieza; 'detalles' son lineas interiores que en una tinta
    se recortan (papel) y en color se pintan."""
    L = []
    # 0) paneles de fondo (solo en color)
    panel = [poly(hexagono(CX, CY, 293), "panel")]
    L.append(("panel", panel, []))

    # 1) circuitos del fondo
    circ = [linea((742, 468), (742, 560), 6, "circuito"), linea((742, 560), (768, 586), 6, "circuito"),
            linea((768, 586), (768, 650), 6, "circuito"),
            rect(733, 459, 18, 18, "circuito"), rect(760, 646, 16, 16, "circuito"),
            linea((318, 572), (360, 572), 6, "circuito"), linea((360, 572), (383, 595), 6, "circuito"),
            rect(306, 564, 16, 16, "circuito")]
    L.append(("circuitos", circ, []))

    # 2) contorno del hexagono
    L.append(("hexagono", [("hexline", HEX, 14, "cian")], []))

    # 3) ala (membrana + huesos)
    E, T = (486, 346), (212, 534)
    F1, F2, F3 = (266, 502), (345, 524), (425, 532)
    ala = [poly([E, T, F1, (318, 486), F2, (393, 500), F3, (466, 502), (512, 486), (528, 440)], "ala"),
           linea(E, T, 16, "lila"),
           linea((522, 470), E, 30, "lila")]
    ala_det = [linea(E, F1, 7, "lila_os"), linea(E, F2, 7, "lila_os"), linea(E, F3, 7, "lila_os")]
    L.append(("ala", ala, ala_det))

    # 4) cola enroscada a la izquierda del cubo y pata trasera derecha
    cola = [poly([(452, 598), (386, 594), (334, 620), (304, 680), (310, 742), (342, 778), (382, 790),
                  (396, 770), (366, 752), (346, 714), (345, 670), (368, 638), (410, 628),
                  (446, 632)], "lila"),
            poly([(380, 760), (420, 756), (400, 800)], "rosa"),            # punta de la cola
            poly([(660, 626), (702, 640), (738, 690), (752, 748), (728, 774), (708, 762), (720, 730),
                  (702, 690), (668, 668)], "lila")]
    cola_det = [linea((372, 634), (336, 690), 6, "lila_os"), linea((336, 690), (342, 744), 6, "lila_os"),
                linea((342, 744), (366, 766), 6, "lila_os")]
    L.append(("cola", cola, cola_det))

    # 5) cabeza, cuello y pecho
    cuerpo = [poly([(580, 372), (622, 352), (665, 340), (712, 358), (760, 382), (800, 404), (808, 420),
                    (764, 428), (724, 440), (784, 460), (774, 477), (718, 484), (668, 474), (634, 484),
                    (614, 522), (602, 578), (520, 592), (516, 520), (536, 446), (552, 400)], "lila"),
              poly([(622, 356), (644, 348), (566, 334)], "rosa"),          # cuernos hacia atras
              poly([(664, 344), (690, 352), (626, 330)], "rosa"),
              poly([(764, 425), (780, 422), (774, 440)], "blanco"),        # dientes
              poly([(742, 431), (756, 428), (750, 445)], "blanco"),
              poly([(758, 452), (772, 456), (762, 440)], "blanco")]
    cuerpo_det = [poly([(684, 380), (712, 385), (703, 397), (682, 393)], "ojo"),
                  linea((628, 462), (652, 452), 7, "lila_os"),   # escamas del cuello
                  linea((612, 492), (636, 488), 7, "lila_os"),
                  linea((600, 524), (622, 526), 7, "lila_os"),
                  linea((588, 380), (562, 410), 6, "lila_os")]
    L.append(("cuerpo", cuerpo, cuerpo_det))

    # 6) cubo
    cubo = [poly([C_TOP, C_DER, C_CEN, C_IZQ], "cubo_a"),
            poly([C_IZQ, C_CEN, C_BAJO, C_BI], "cubo_i"),
            poly([C_CEN, C_DER, C_BD, C_BAJO], "cubo_d")]
    cubo_det = [linea(C_CEN, C_IZQ, 6, "arista"), linea(C_CEN, C_DER, 6, "arista"),
                linea(C_CEN, C_BAJO, 6, "arista")]
    L.append(("cubo", cubo, cubo_det))

    # 7) brazos con garras sobre el cubo
    brazos = [poly([(612, 528), (642, 540), (668, 590), (684, 614), (670, 618), (662, 606), (654, 620),
                    (642, 604), (632, 612), (626, 586), (616, 560)], "lila"),
              poly([(536, 538), (512, 548), (476, 600), (460, 616), (476, 619), (486, 607), (496, 620),
                    (506, 603), (518, 610), (526, 582), (530, 562)], "lila")]
    L.append(("brazos", brazos, []))

    if con_texto:
        # 8) placa PARADOX y 9) letras
        placa = chaflan(198, 126, 882, 316, 18)
        L.append(("placa_paradox", [poly(placa, "panel"), ("polyline_c", placa, 10, "cian")], []))
        L.append(("paradox", texto("PARADOX", 234.5, 149.5, 11, 11, 12, "rosa"), []))
        # 10) placa PIXEL y 11) letras
        placa = chaflan(266, 796, 814, 950, 14)
        L.append(("placa_pixel", [poly(placa, "panel"), ("polyline_c", placa, 10, "verde")], []))
        L.append(("pixel", texto("PIXEL", 302, 821, 12, 8, 14, "menta"), []))

    # 12) particulas
    part = [rect(178, 424, 14, 14, "rosa"), rect(146, 598, 12, 12, "cian"), rect(206, 702, 10, 10, "cian"),
            rect(848, 418, 14, 14, "cian"), rect(886, 520, 10, 10, "rosa"), rect(836, 604, 12, 12, "cian"),
            rect(906, 468, 8, 8, "cian")]
    L.append(("particulas", part, []))
    return L


# ---------------------------------------------------------------- SVG
def svg_forma(f, color_de, extra=""):
    tipo = f[0]
    if tipo == "poly":
        return f'<polygon points="{pts(f[1])}" fill="{color_de(f[2])}"{extra}/>'
    if tipo == "rect":
        x, y, w, h = f[1]
        return f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" fill="{color_de(f[2])}"{extra}/>'
    if tipo == "line":
        (a, b), w = f[1], f[2]
        return (f'<line x1="{a[0]}" y1="{a[1]}" x2="{b[0]}" y2="{b[1]}" stroke="{color_de(f[3])}" '
                f'stroke-width="{w}" stroke-linecap="square"{extra}/>')
    if tipo in ("hexline", "polyline_c"):
        return (f'<polygon points="{pts(f[1])}" fill="none" stroke="{color_de(f[3])}" '
                f'stroke-width="{f[2]}" stroke-linejoin="miter"{extra}/>')
    if tipo == "rects":
        d = "".join(f"M{x:.1f} {y:.1f}h{w:.1f}v{h:.1f}h{-w:.1f}z" for x, y, w, h in f[1])
        return f'<path d="{d}" fill="{color_de(f[2])}"{extra}/>'
    raise ValueError(tipo)


def silueta(f, col="#000"):
    """La misma forma engordada HUECO px: sirve para recortar (o tapar) lo que queda debajo."""
    g = 2 * HUECO
    tipo = f[0]
    if tipo in ("poly", "rect", "rects"):
        base = svg_forma(f, lambda c: col)
        return base[:-2] + f' stroke="{col}" stroke-width="{g}" stroke-linejoin="miter"/>'
    if tipo == "line":
        (a, b), w = f[1], f[2]
        return (f'<line x1="{a[0]}" y1="{a[1]}" x2="{b[0]}" y2="{b[1]}" stroke="{col}" '
                f'stroke-width="{w + g}" stroke-linecap="square"/>')
    if tipo in ("hexline", "polyline_c"):
        return (f'<polygon points="{pts(f[1])}" fill="none" stroke="{col}" stroke-width="{f[2] + g}" '
                f'stroke-linejoin="miter"/>')
    raise ValueError(tipo)


def construir_svg(variante, con_texto=True, caja=(0, 0, 1080, 1080), titulo="PARADOX PIXEL"):
    """variante: 'color' | 'color_fondo' | ('tinta', hex)"""
    tinta = variante[1] if isinstance(variante, tuple) else None
    capas_ = capas(con_texto)
    if tinta:
        color_de = lambda c: "none" if c == "panel" else tinta
    else:
        color_de = lambda c: COLOR[c]

    defs, cuerpo = [], []
    # cada pieza recorta a las de debajo con un hueco de HUECO px
    for i, (nombre, formas, det) in enumerate(capas_):
        defs.append(f'<g id="k_{nombre}">' + "".join(silueta(f) for f in formas) + "</g>")
    nombres = [c[0] for c in capas_]
    for i, (nombre, formas, det) in enumerate(capas_):
        if nombre == "panel":
            if tinta:
                continue            # en una tinta el panel es el papel
            cuerpo.append(f'<g id="{nombre}">' + "".join(svg_forma(f, color_de) for f in formas) + "</g>")
            continue
        encima = nombres[i + 1:]
        mascara = [f'<rect x="-10" y="-10" width="1100" height="1100" fill="#fff"/>']
        mascara += [f'<use href="#k_{n}"/>' for n in encima]
        if tinta and det:            # en una tinta los detalles son lineas de papel
            mascara += [svg_forma(d, lambda c: "#000") for d in det]
        defs.append(f'<mask id="m_{nombre}" maskUnits="userSpaceOnUse" x="-10" y="-10" width="1100" '
                    f'height="1100">' + "".join(mascara) + "</mask>")
        # los fondos de panel (placas) no se recortan: solo tapan lo de debajo
        fondo_placa = "".join(svg_forma(f, color_de) for f in formas if f[-1] == "panel" and not tinta)
        dibujo = "".join(svg_forma(f, color_de) for f in formas if f[-1] != "panel")
        if not tinta:
            dibujo += "".join(svg_forma(d, color_de) for d in det)
        cuerpo.append(f'<g id="{nombre}">{fondo_placa}<g mask="url(#m_{nombre})">{dibujo}</g></g>')

    x, y, w, h = caja
    fondo = ""
    if variante == "color_fondo":
        fondo = f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{COLOR["fondo"]}"/>'
    return (f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" '
            f'viewBox="{x} {y} {w} {h}" width="{w}" height="{h}">\n<title>{titulo}</title>\n'
            f'<defs>{"".join(defs)}</defs>\n{fondo}\n' + "\n".join(cuerpo) + "\n</svg>\n")


def construir_svg_imprenta(variante, papel, con_texto=True, caja=(0, 0, 1080, 1080)):
    """Igual que construir_svg pero sin mascaras (100% vectorial en PDF): las separaciones se
    pintan con el color del papel (fuera) y del panel (dentro del hexagono y las placas)."""
    tinta = variante[1] if isinstance(variante, tuple) else None
    capas_ = capas(con_texto)
    color_de = (lambda c: "none" if c == "panel" else tinta) if tinta else (lambda c: COLOR[c])
    base = [hexagono(CX, CY, 293)]
    if con_texto:
        base += [chaflan(198, 126, 882, 316, 18), chaflan(266, 796, 814, 950, 14)]
    defs = ('<clipPath id="base">' + "".join(f'<polygon points="{pts(b)}"/>' for b in base) + "</clipPath>")
    cuerpo = []
    x, y, w, h = caja
    cuerpo.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{papel}"/>')
    for nombre, formas, det in capas_:
        if nombre == "panel":
            if not tinta:
                cuerpo.append("".join(svg_forma(f, color_de) for f in formas))
            continue
        hueco = "".join(silueta(f, papel) for f in formas)
        if not tinta:
            hueco += '<g clip-path="url(#base)">' + "".join(silueta(f, COLOR["panel"]) for f in formas) + "</g>"
        cuerpo.append(hueco)
        cuerpo.append("".join(svg_forma(f, color_de) for f in formas if f[-1] != "panel" or not tinta))
        if det:
            cuerpo.append("".join(svg_forma(d, (lambda c: papel) if tinta else color_de) for d in det))
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{x} {y} {w} {h}" width="{w}" height="{h}">'
            f'<title>PARADOX PIXEL</title><defs>{defs}</defs>' + "\n".join(cuerpo) + "</svg>\n")


# ---------------------------------------------------------------- variantes
CAJA_LOGO = (110, 110, 860, 860)     # recorte cuadrado con margen
CAJA_ISO = (170, 220, 760, 650)

VARIANTES = [
    # nombre, variante, con_texto, caja
    ("paradox-pixel_color_fondo-oscuro", "color_fondo", True, CAJA_LOGO),
    ("paradox-pixel_color", "color", True, CAJA_LOGO),
    ("paradox-pixel_una-tinta_negro", ("tinta", "#111014"), True, CAJA_LOGO),
    ("paradox-pixel_una-tinta_blanco", ("tinta", "#ffffff"), True, CAJA_LOGO),
    ("paradox-pixel_una-tinta_lila", ("tinta", "#8166c6"), True, CAJA_LOGO),
    ("isotipo_color_fondo-oscuro", "color_fondo", False, CAJA_ISO),
    ("isotipo_color", "color", False, CAJA_ISO),
    ("isotipo_una-tinta_negro", ("tinta", "#111014"), False, CAJA_ISO),
    ("isotipo_una-tinta_blanco", ("tinta", "#ffffff"), False, CAJA_ISO),
]


def png(svg, ancho, fondo=None):
    return Image.open(io.BytesIO(resvg_py.svg_to_bytes(svg_string=svg, width=ancho, background=fondo)))


def main():
    d_svg, d_png, d_imp = (os.path.join(AQUI, n) for n in ("svg", "png", "imprenta"))
    for d in (d_svg, d_png, d_imp):
        os.makedirs(d, exist_ok=True)

    svgs = {}
    for nombre, var, con_texto, caja in VARIANTES:
        s = construir_svg(var, con_texto, caja)
        svgs[nombre] = s
        with open(os.path.join(d_svg, nombre + ".svg"), "w", encoding="utf-8") as f:
            f.write(s)
        for ancho in (512, 1024, 2048):
            png(s, ancho).save(os.path.join(d_png, f"{nombre}_{ancho}.png"), optimize=True)
        print("ok", nombre)

    # favicon (isotipo a color con fondo)
    iso = png(svgs["isotipo_color_fondo-oscuro"], 256)
    lado = max(iso.size)
    cuadro = Image.new("RGBA", (lado, lado), COLOR["fondo"])
    cuadro.paste(iso, ((lado - iso.width) // 2, (lado - iso.height) // 2), iso)
    cuadro.save(os.path.join(AQUI, "favicon.ico"), sizes=[(16, 16), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])

    # imprenta: PDF vectorial (Inkscape) y TIFF CMYK 300 ppp (ImageMagick + perfil SWOP)
    for f in os.listdir(d_imp):
        os.remove(os.path.join(d_imp, f))
    srgb = os.path.join(os.path.dirname(MAGICK), "sRGB.icc") if MAGICK else None
    imprenta = [
        ("paradox-pixel_color_fondo-oscuro", "color", COLOR["fondo"], True),
        ("paradox-pixel_color_sobre-blanco", "color", "#ffffff", True),
        ("paradox-pixel_una-tinta_negro", ("tinta", "#000000"), "#ffffff", True),
        ("isotipo_color_sobre-blanco", "color", "#ffffff", False),
    ]
    for nombre, var, papel, con_texto in imprenta:
        s = construir_svg_imprenta(var, papel, con_texto, CAJA_LOGO if con_texto else CAJA_ISO)
        src = os.path.join(d_imp, "_tmp.svg")
        with open(src, "w", encoding="utf-8") as f:
            f.write(s)
        if os.path.exists(INKSCAPE):
            subprocess.run([INKSCAPE, src, "--export-type=pdf",
                            "--export-filename=" + os.path.join(d_imp, nombre + ".pdf")],
                           check=True, capture_output=True)
        os.remove(src)
        if MAGICK and srgb and os.path.exists(PERFIL_CMYK):
            tmp = os.path.join(d_imp, "_tmp.png")
            png(s, 2362).convert("RGB").save(tmp)               # 20 cm a 300 ppp
            subprocess.run([MAGICK, tmp, "-profile", srgb, "-profile", PERFIL_CMYK,
                            "-intent", "Perceptual", "-units", "PixelsPerInch", "-density", "300",
                            "-compress", "lzw", os.path.join(d_imp, nombre + "_CMYK_300ppp.tif")], check=True)
            os.remove(tmp)
        print("imprenta", nombre)

    hoja(svgs)


# ---------------------------------------------------------------- hoja de marca
def hoja(svgs):
    W, H = 2400, 1700
    img = Image.new("RGB", (W, H), "#f4f2f7")
    dr = ImageDraw.Draw(img)
    fuente = lambda t: ImageFont.truetype(r"C:\Windows\Fonts\segoeuib.ttf", t)
    fuente_n = lambda t: ImageFont.truetype(r"C:\Windows\Fonts\segoeui.ttf", t)
    dr.text((80, 50), "PARADOX PIXEL · logo minimalista", fill="#15121e", font=fuente(54))

    def celda(x, y, w, h, nombre, fondo, etiqueta, oscuro_txt=True):
        dr.rounded_rectangle((x, y, x + w, y + h), 24, fill=fondo)
        im = png(svgs[nombre], int(min(w, h) * 0.86))
        img.paste(im, (x + (w - im.width) // 2, y + (h - im.height) // 2 - 10), im)
        dr.text((x + 24, y + h - 46), etiqueta, fill="#15121e" if oscuro_txt else "#f4f2f7", font=fuente_n(26))

    t = 520
    celda(80, 150, t, t, "paradox-pixel_color_fondo-oscuro", COLOR["fondo"], "Color · fondo oscuro", False)
    celda(640, 150, t, t, "paradox-pixel_color", "#ffffff", "Color · transparente")
    celda(1200, 150, t, t, "paradox-pixel_una-tinta_negro", "#ffffff", "Una tinta · negro")
    celda(1760, 150, t, t, "paradox-pixel_una-tinta_blanco", "#2a2440", "Una tinta · blanco", False)
    celda(80, 710, t, t, "paradox-pixel_una-tinta_lila", "#ffffff", "Una tinta · lila")
    celda(640, 710, t, t, "isotipo_color_fondo-oscuro", COLOR["fondo"], "Isotipo · color", False)
    celda(1200, 710, t, t, "isotipo_una-tinta_negro", "#ffffff", "Isotipo · una tinta")
    celda(1760, 710, t, t, "isotipo_color", "#e9e4f3", "Isotipo · transparente")

    # paleta
    x = 80
    y = 1290
    dr.text((80, y - 40), "Paleta", fill="#15121e", font=fuente(34))
    for k in ("fondo", "panel", "cian", "rosa", "lila", "lila_os", "ala", "menta", "verde"):
        dr.rounded_rectangle((x, y + 10, x + 230, y + 160), 16, fill=COLOR[k])
        c = CMYK[k]
        dr.text((x, y + 172), f"{k}  {COLOR[k]}", fill="#15121e", font=fuente(24))
        dr.text((x, y + 204), f"C{c[0]} M{c[1]} Y{c[2]} K{c[3]}", fill="#4a4458", font=fuente_n(24))
        x += 250
    img.save(os.path.join(AQUI, "hoja_de_marca.png"), optimize=True)
    print("hoja ok")


if __name__ == "__main__":
    main()
