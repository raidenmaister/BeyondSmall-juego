# Créditos del tráiler de Beyond Small

## Música

| Obra | Autor | Licencia | Origen |
|---|---|---|---|
| **Hall of the Mountain King** (grabación) | Kevin MacLeod (incompetech.com) | [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/) | <https://incompetech.com/music/royalty-free/mp3-royaltyfree/Hall%20of%20the%20Mountain%20King.mp3> |
| *I Dovregubbens hall* (*Peer Gynt*, 1875), la composición | Edvard Grieg (1843–1907) | Dominio público | — |

La licencia CC BY 4.0 permite el uso comercial y las obras derivadas (aquí se ha recortado y se le han ajustado los volúmenes) **siempre que se acredite al autor**. La atribución **no aparece en el tráiler** (se quitó de la pantalla final): tiene que ir en los créditos del juego y en la descripción del vídeo en Steam/YouTube, o la licencia no se cumple. Texto recomendado por el autor:

> "Hall of the Mountain King" Kevin MacLeod (incompetech.com)
> Licensed under Creative Commons: By Attribution 4.0 License
> http://creativecommons.org/licenses/by/4.0/

El archivo descargado se guarda en `musica/descarga/` (fuera del repositorio). Para rehacer la edición: descargarlo de la URL de arriba, convertirlo con `ffmpeg -i "Hall of the Mountain King.mp3" -ar 48000 musica/descarga/original.wav` y ejecutar `musica/editar_musica.py`.

## Efectos de sonido

Todos los efectos que suenan son **el audio del propio juego**, grabado con cada toma por Unity Recorder (golpes, pasos, chillidos de Bolita, fogata…). No se añadió ningún efecto externo. Sus créditos están en el proyecto:

- `Assets/Audio/SFX/CREDITOS.txt` (Freesound, todos CC0).
- `Assets/Menu/CREDITOS.txt` y los créditos del juego.

## Tipografías

| Fuente | Uso | Autor | Licencia |
|---|---|---|---|
| **Archivo Black** | Rótulos y título | Omnibus-Type | [SIL Open Font License 1.1](https://openfontlicense.org/) · <https://fonts.google.com/specimen/Archivo+Black> |
| **Inter** | Línea de crédito de la música | Rasmus Andersson | SIL Open Font License 1.1 · <https://fonts.google.com/specimen/Inter> |

Las sirve HyperFrames (incluidas en su paquete o descargadas de Google Fonts a su caché).

## Imagen

- Todo el metraje es del juego, grabado dentro de Unity. Los modelos de bichos de Sketchfab (CC BY) ya están acreditados en el juego (ver sus créditos y `Assets/Modelos`).
- Logo **Made with Unity**: `montaje/assets/unity_logo.png`, exportado del propio editor (`PlayerSettings.SplashScreenLogo.unityLogo`). Marca de Unity Technologies; su uso lo regulan las directrices de marca de Unity.
- Iconos de las fórmulas de armas: los del inventario del juego (`montaje/assets/iconos/`).
- Logo de **PARADOX PIXEL**: `Docs/Logo/png/paradox-pixel_color_1024.png` (del equipo).

## Herramientas

| Herramienta | Para qué |
|---|---|
| Unity 6 (URP) + Modo Trailer del juego | Imagen |
| Unity Recorder 5.1.8 | Grabación fotograma a fotograma a 1080p60 con audio |
| HyperFrames 0.9.58 (+ GSAP) | Capa gráfica: rótulos y pantalla final, con transparencia |
| ffmpeg | Corte, mezcla, normalización y codificación final |
| Python 3.12 + librosa, soundfile, numpy | Análisis de pulso y frases de la música; edición de la música |
| ImageMagick | Hojas de contactos para revisar las tomas |

**Instalado durante este trabajo:** `librosa` y `soundfile` (pip, Python 3.12), con sus dependencias. Nada más.
