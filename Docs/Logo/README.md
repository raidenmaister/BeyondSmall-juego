# PARADOX PIXEL · logo minimalista

Versión limpia del logo del equipo (`logo.jpg`): mismos elementos (hexágono, dragón enroscado
en el cubo, placas PARADOX y PIXEL, circuitos y partículas) con colores planos y suaves,
sin brillos de neón ni ruido.

Todo se genera con `py -3.12 generar_logo.py` (requiere `resvg-py`, `Pillow`, Inkscape e ImageMagick).
Para cambiar colores o formas, edita el script y vuelve a ejecutarlo.

## Qué archivo usar

| Uso | Archivo |
|---|---|
| Web, redes, juego (fondo oscuro) | `png/paradox-pixel_color_fondo-oscuro_*.png` |
| Sobre cualquier fondo | `png/paradox-pixel_color_*.png` (transparente) |
| Editar / escalar sin perder calidad | `svg/*.svg` |
| Sellos, grabado, vinilo, fotocopia | `svg/paradox-pixel_una-tinta_negro.svg` |
| Sobre fondos oscuros a una tinta | `svg/paradox-pixel_una-tinta_blanco.svg` |
| Avatar, icono de app | `png/isotipo_*.png` |
| Pestaña del navegador | `favicon.ico` |
| Imprenta (vectorial) | `imprenta/*.pdf` |
| Imprenta (CMYK, 20 cm a 300 ppp, perfil SWOP) | `imprenta/*_CMYK_300ppp.tif` |

Los PNG van en 512, 1024 y 2048 px. Los PDF son 100 % vectoriales (en RGB); si la imprenta
pide PDF en CMYK, pásales los valores de la paleta o los TIFF CMYK.

## Paleta

| Nombre | HEX | CMYK |
|---|---|---|
| fondo | `#15121e` | C80 M80 Y45 K70 |
| panel | `#211b31` | C75 M78 Y35 K55 |
| cian (contornos) | `#6ccfe3` | C52 M0 Y10 K0 |
| rosa (PARADOX) | `#ef8ac0` | C0 M55 Y0 K0 |
| lila (dragón) | `#b597e9` | C30 M42 Y0 K0 |
| lila oscuro | `#8166c6` | C55 M62 Y0 K0 |
| ala | `#e3a3cf` | C5 M40 Y0 K0 |
| menta (PIXEL) | `#bdf0bf` | C25 M0 Y32 K0 |
| verde (placa PIXEL) | `#7fd6a6` | C48 M0 Y38 K0 |
