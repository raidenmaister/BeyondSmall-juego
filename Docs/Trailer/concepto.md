# Tráiler de lanzamiento de Beyond Small · concepto y guion (versión 3)

**Duración:** 90 s (4,6 s de logos + 81,6 s de juego + 4 s de pantalla final) · 1920×1080 · 60 fps
**Archivo:** `salida/beyond-small_trailer_1080p60.mp4` (no se sube al repo; se rehace con `py -3.12 montar.py`)

## La idea

> **Pasas de largo midiendo 2 centímetros. Todo el aula se gira a mirarte. Luego se miran entre ellos. Luego salen a por ti.**

El tráiler es *En la gruta del rey de la montaña* (Grieg): empieza de puntillas y acaba con toda la orquesta descontrolada, igual que el juego.

- **Apertura:** logos sobre negro, fundido, y el niño pasa andando entre los animales, que giran para seguirlo. Dos de ellos se miran. Salen a por él. Persecución vista desde la manada y desde arriba: *MIDES 2 CENTÍMETROS.*
- **Una cuenta:** *4 PILAS. / 4 ESCENARIOS. / 4 COLOSOS.*
- **CRAFTEA TUS ARMAS.** El inventario del juego, dos veces: se arrastran dos objetos a «CREAR ARMA», sale el arma y, sin corte, el niño pega con ella. Después, un plano largo en el que la cámara lo rodea por detrás mientras cambia de arma (lanza, hacha, mazo, martillo de cuerno) y sigue pegando.
- **Tramo frenético:** la hecatombe a un plano por compás y la coda a un plano cada medio compás, siempre combate o persecución, hasta la cabina y el aula vista desde arriba.
- **Remate:** silencio. Fogata de noche con el niño… y los bichos que lo perseguían, sentados alrededor. *TAMBIÉN PUEDES COCINAR.* Acorde final y título.

Regla de cámara: **al niño solo se le ve de espaldas** (o no sale). En el plano de la órbita la cámara va de un hombro al otro por detrás.

## La música

«Hall of the Mountain King», Kevin MacLeod (CC BY 4.0). `musica/editar_musica.py` la recorta a 90,5 s cortando solo en límites de frase. La atribución va en los créditos y en la descripción del vídeo (ver `CREDITOS.md`), no en el tráiler.

| Sección | Tiempo | Qué pasa |
|---|---|---|
| (logos) | 0,00 – 4,60 | PARADOX PIXEL, Made with Unity. Silencio. |
| A · te miran | 4,60 – 13,78 | Pasas de largo; giran; se miran; salen a por ti |
| A · huida | 13,78 – 22,65 | Persecución; 2 centímetros; 4 pilas |
| B · armas | 22,65 – 37,42 | Inventario ×2 y órbita con cambios de arma |
| B · escenarios | 37,42 – 50,14 | Aula, colmena, hormiguero, cloaca |
| C · colosos | 50,14 – 61,51 | Bolita, Reina Abeja, Reina Hormiga, Rey Rata |
| C · hecatombe | 61,51 – 71,45 | Un plano por compás |
| D · coda | 71,45 – 83,5 | Un plano cada medio compás; la cabina; crecer |
| (silencio) | 83,5 – 86,18 | La fogata con invitados |
| E · acorde | 86,18 | Título |

Los compases y pulsos están en `musica/tiempos.json`; todos los cortes caen en un pulso.

## Guion

La fuente de verdad es `guion.json` (planos, textos y logos). Para cambiar un plano se toca una línea y se ejecuta `montar.py`.

## Decisiones que conviene saber

1. **Logos al principio.** Va contra el consejo de Alva (empezar con gameplay); se pidió así. Duran 4,6 s.
2. **Bolita a cuatro patas (cambio en el juego).** El modelo es un hámster bípedo con esqueleto completo. `Assets/Hamster/Scripts/BolitaCuatroPatas.cs` apaga su animación de andar erguido y posa el esqueleto por código: tronco tumbado, brazos como patas delanteras, galope según lo que avanza. También lo apoya en el suelo (antes flotaba 1,85 u). Se pone solo al cargar la escena.
3. **Bolita no sale de Hamsterlandia.** El juego no le deja; la persecución se rodó en su feria, con la cámara por encima del lomo.
4. **Animaciones de arma (cambio en el juego, versión 2).** `Armas.cs` usa los clips `ataque_arma1..3` al empuñar un arma.
5. **Nadie atraviesa a nadie: es puesta en escena.** El juego no tiene colisión entre cuerpos. Durante las tomas, el director separa a los bichos entre sí y del niño (`DirectorTrailer.separar`) y los hace parar a su distancia de ataque. En el juego siguen pudiendo solaparse.
6. **Hojas de papel.** No tienen colisión y el niño se hundía en ellas: en cada toma se apagan las de la zona (`QuitarPapeles`).
7. **Reina Abeja.** Su modelo se daba la vuelta y volaba de espaldas (fallo del juego, en `ModeloVivo`): en la toma se le fija el sentido. El picado, la esquiva y el remate son mecánica real; va a cámara lenta (0,72×).
8. **Reina Hormiga.** Las obreras que cruzaban la cámara por el aire (fallo del juego) se apagan en la toma.
9. **Rey Rata.** El modelo no trae animación de ataque. En la toma se usa su arranque de carrera como mordisco, se apaga la luz roja de los ojos, se añade luz de relleno y el empujón lo recibe un muñeco.
10. **Final.** Se apagan las manchas de pared (se veían a través del cristal de la cápsula) y las flores colgadas del techo (desde la altura del niño grande parecían flotar).
11. **Cloaca.** Va a 0,55× para cortar antes de que aparezca el aviso «En el agua sucia».
12. **Luces de relleno** en hormiguero, cloaca, Rey Rata y fogata: sin ellas no se ve nada en vídeo.

## Cómo rehacerlo

1. **Tomas** (Unity): `Herramientas > Trailer > Entrar en Play para grabar` y luego `Herramientas > Trailer > Rodar > …` (una entrada por toma, o «TODAS las tomas seguidas»; el final `f1` aparte y el último). Código en `Assets/Trailer/Editor/TomasTrailer.cs`.
2. **Música**: `py -3.12 musica/editar_musica.py` (necesita `musica/descarga/original.wav`, ver `CREDITOS.md`).
3. **Gráficos**: `py -3.12 montaje/generar.py` y `node .agents/skills/hyperframes/scripts/plugin-cli.mjs render --format mov -f 60 -o renders/graficos.mov` dentro de `montaje/`.
4. **Montaje**: `py -3.12 montar.py`.

Para cambiar la llamada a la acción: `"cta"` en `guion.json` (y repetir 3 y 4).
