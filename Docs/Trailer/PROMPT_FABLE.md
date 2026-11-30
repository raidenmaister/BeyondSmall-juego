# Misión: el tráiler de lanzamiento de Beyond Small

Vas a dirigir, grabar, montar y entregar el **tráiler de lanzamiento de Beyond Small**, el juego de este repositorio. No quiero un tráiler correcto: quiero uno que la gente vea entero y quiera más. Lo harás siguiendo **al pie de la letra la filosofía de Alva Majo** sobre tráilers de juegos indie, y con su personalidad.

Pero **no copies sus tráilers**. No repitas el "mando con un 8", no repitas la frase que se completa de *Pureya* ni la estructura de *Shipped*. Entiende **por qué** funcionan y crea algo **propio**, que solo podría existir para este juego.

Tienes libertad total para decidir el concepto, la música, las herramientas y el montaje. Si una herramienta te falta, instálala. Si necesitas música, efectos, fuentes o recursos, búscalos, descárgalos (con licencia válida) o créalos. Decide tú lo mejor y justifícalo.

**Trabajas completamente solo.** No voy a estar frente a la computadora: nadie va a jugar por ti, aprobar nada ni responder preguntas. **Nunca te detengas a esperar una respuesta.** Si algo te bloquea, encuentra otra forma de hacerlo por tu cuenta y anótalo en el informe final. Cuando haya que elegir, decide tú con el criterio de Alva y sigue adelante.

---

## 1. Lee esto antes de nada

1. **`Docs/Videos/alva-majo-trailer-decente.md`**: la transcripción completa del video *Cómo hacer un tráiler decente para tu videojuego*, con fotogramas y un resumen de cada consejo. Es tu biblia. Léelo entero, no solo el resumen.
2. **`Docs/Videos/alva-majo-disenar-con-sentido.md`** y **`Docs/Videos/alva-majo-mejora-la-jugabilidad.md`**: para entender la visión del juego y el tono de Alva.
3. **`Docs/Videos/README.md`**: qué se cambió en el juego por esos videos.
4. **`Docs/Logo/README.md`**: el logo del equipo, PARADOX PIXEL, en SVG/PNG con su paleta.
5. El **MEMORY.md** del proyecto, que se carga solo, con las reglas del repo.

La carpeta `Docs/Videos/` está en `.gitignore` y es solo local. Léela, pero nunca la subas.

## 2. La filosofía que manda (resumen; los detalles están en el MD)

- Quien ve el tráiler **no conoce el juego**: ha llegado a la página de Steam y decide en segundos. **Gameplay desde el primer segundo.** Nada de intros lentas de película ni pantallas en negro con texto épico.
- **Ni logos ni calificaciones al principio.** El logo de PARADOX PIXEL y el título van al final, con la información.
- **Enseña lo mejor del juego y exagéralo un poco**, sin mentir: el juego tiene que cumplir lo que promete el tráiler.
- **Nada de menús ni inventarios**, salvo que algo visual sea clave y se entienda al instante.
- **Nadie lee.** Como mucho, frases cortas "inevitables de leer", con fuente gruesa y sin serifas, bien integradas y con fondo animado. El texto dentro del juego no cuenta.
- **No temas los spoilers.** Son escenas fuera de contexto que se olvidan; guardarte lo bueno da un tráiler que no convence.
- **Nada de tráiler misterioso**: tiene que quedar claro qué es el juego y cómo se juega.
- **La música manda.** Elígela **antes** de montar y construye todo a su ritmo: cortes en los golpes, cambios de sección cuando cambia la música.
- **Duración entre 40 s y 1:30.** Mejor corto y al grano: si lo ven entero, se quedan con ganas de más.
- Y lo más importante: **si rompes una regla, que sea sabiendo por qué.**

**La personalidad de Alva** también es parte del encargo:
- Humor seco y autoirónico; honestidad brutal.
- Ingenio en lugar de presupuesto: resolver con una buena idea lo que otros resuelven con dinero.
- Ritmo y cero relleno.

El tráiler puede tener un guiño de humor, siempre que no frene el ritmo ni tape el gameplay.

## 3. El juego que vas a vender

**Premisa:** te despiertas **diminuto** dentro de una cabina de crecimiento, en medio de una casa que ahora es un mundo gigante. Para volver a tu tamaño necesitas **4 baterías verdes**, y cada una la guarda un coloso. La fantasía central es **ser minúsculo en un mundo enorme**. Ese es el gancho que tiene que entenderse en los primeros segundos.

**Verbos:** explorar (correr, saltar, agacharse, trepar, **planear**) y **pelear** (combos, bloquear, golpe cargado, escudo).

**Mecánicas** (enseña las más visuales y originales):
- Combate cuerpo a cuerpo con mucho juice: temblor de cámara, congelado de golpes, chispas, números de daño, squash & stretch.
- **8 armas de fusión** hechas con objetos del mundo: lanza de lápiz, navaja, pica venenosa, martillo de cuerno… Hechas por código, con iconos.
- Crafteo y mejoras (guantes, botas, **planeador**, peto), cocinar carne en la fogata, comer, antorcha, pociones y vendas.
- **Ciclo día/noche** con luciérnagas y luna; los bichos duermen de noche.
- Mapa con brújula, misiones y logros, refugios, guardado de partida.

**Escenarios** (cada uno con su identidad visual):
- **La cabina** donde despiertas.
- **El salón/aula gigante**: lápices, gomas, clips y chinchetas a escala de rascacielos.
- **El jardín exterior.**
- **El hormiguero**: túneles enormes bajo tierra, hasta la cámara de la Reina.
- **La colmena** dentro de un árbol hueco.
- **La cloaca**, con ratas.
- **Hamsterlandia**: un parque de feria carnavalesco en una esquina del salón, con un laberinto de tubos.

**Bichos** (modelos animados): hormigas, abejas, arañas, ciempiés, cochinillas, escarabajos, larvas, lombrices, mariposas, orugas y ratas.

**Jefes, en el orden en que aparecen:**
1. **Bolita**, el hámster. **No se le puede matar**: te persigue por el laberinto de tubos de su feria mientras huyes con la pila, entre música tétrica y risas.
2. **La Reina Abeja**, en la colmena.
3. **La Reina Hormiga**, en lo más profundo del hormiguero.
4. **El Rey Rata**, jefe final en la cloaca.

**La hecatombe final** (`Assets/Progresion/Scripts/Hecatombe.cs`): tras el Rey Rata, oleadas de **cientos de bichos furiosos** te rodean camino de la cabina, y cada ~25 s pasa algo absurdo:
- Las ratas empujan un borrador gigante cuesta abajo.
- Llueven chinchetas.
- Las cochinillas disparan tuercas con una liga.
- Hay hormigas en conga y un escuadrón kamikaze de abejas.
- Una hormiga se arma con una lanza de lápiz.

**Es tu material más épico y más divertido.** Las escenas de miles de bichos tienen que estar.

**El final:** la máquina de crecimiento y los créditos con fotos.

Investiga el código y juega o recorre la escena para descubrir más. Los scripts están en `Assets/` (`Progresion`, `Juice`, `Armas`, `Hormiguero`, `Colmena`, `Cloaca`, `Hamster`, `Final`, `DayNight`…).

## 4. Las herramientas que ya tienes (y las que puedes añadir)

**Ya instalado y probado:**
- **Unity 6 (URP)**, conectado por el **MCP de Unity** (`mcp__unityMCP__*`): play/stop, ejecutar C#, mover cámaras, capturas, paquetes, consola. Escena principal: `Assets/ClassRoom/Class_rom_exemple.unity`. Menú: `Assets/Menu/MenuPrincipal.unity`.
- **Modo Trailer** (`Assets/Trailer/Scripts/ModoTrailer.cs`): tonemapping neutro, bloom con suciedad de lente, DOF bokeh que enfoca al jugador, rayos de sol, SSAO alto, sombras 4096, MSAA + SMAA, render scale 1.25. Se activa con `Ajustes.Trailer = true; Ajustes.Aplicar();`. **F1 oculta el HUD**. Lo restaura todo al apagarse.
- **Unity Recorder 5.1.8**: grabación offline fotograma a fotograma (60 fps perfectos aunque el PC no llegue) y `RecorderTrack` para Timeline.
- **Cinemachine 3** y Timeline, para movimientos de cámara programados.
- **HyperFrames 0.9.58**: skills en `.claude/skills/` (`hyperframes`, `hyperframes-cli`, `media-use`…), Chrome Headless Shell instalado, render probado. El CLI se usa con `node .agents/skills/hyperframes/scripts/plugin-cli.mjs <comando>`. Úsalo para el montaje, los textos animados y la pantalla final, **si decides que es lo mejor**.
- **ffmpeg 9 / ffprobe**, **ImageMagick 7**, **Inkscape 1.4**, **Node.js 26**.
- **Python 3.12** (`py -3.12`) con Pillow, resvg-py, vtracer y **faster-whisper en GPU** (RTX 4050).
- El plugin **watch-video**, para "ver" tu propio tráiler: extrae fotogramas y te deja revisar ritmo y legibilidad.

**Puedes instalar lo que necesites** (por ejemplo librosa o aubio para detectar el ritmo, o una librería de audio). Prioriza herramientas gratuitas y de fuentes oficiales, y apunta en el informe final todo lo que instalaste. Si una instalación falla o te la bloquean, busca una alternativa que no la necesite en lugar de esperar.

**Trucos ya conocidos de este proyecto:**
- En Play por MCP pon `Application.runInBackground = true`, o el tiempo no avanza con Unity en segundo plano.
- Para saltar la intro de "despertar": `Ajustes.IntroPendiente = false` antes de Play, o destruye `IntroDespertar` y el volumen `VolumenIntro`.
- La hora del día se controla con `DayNightCycle.Instance.hora` (+ `pausado`, + `AplicarAhora()`). Los atardeceres lucen mucho con los rayos de sol del Modo Trailer.
- `ModeloVivo.SiempreVisible` desactiva el corte por distancia de los bichos, para planos con multitudes.
- Hay unos 313 bichos en la escena; para escenas con miles, clónalos solo durante la grabación. La grabación offline del Recorder permite que el PC vaya lento sin que se note en el video.
- Unity Recorder graba a 1920×1080 aunque la ventana de juego sea más pequeña: configura la salida explícitamente.

## 5. La música (lo primero que decides)

Elige la música **antes** de grabar o montar, y construye el tráiler sobre ella. Opciones (decide tú):
- **Música libre de derechos o con licencia clara**: CC0, CC-BY (con atribución), o bibliotecas como Pixabay Music, Free Music Archive, Kevin MacLeod, OpenGameArt… Guarda la licencia y la URL de origen.
- **La música del propio juego** (`Assets/Audio/`, `MusicaSintetica.cs` de la hecatombe), si tiene la energía necesaria.
- **Componerla o generarla tú**, si crees que da un resultado mejor y propio.

Requisitos:
- Encaja con un juego **épico, divertido y un poco absurdo** sobre ser diminuto.
- Tiene secciones claras para marcar el ritmo del montaje.
- Su licencia permite usarla en un tráiler comercial en Steam y YouTube.

Analiza los tiempos (BPM, golpes, cambios de sección) **con código** y úsalos para colocar los cortes.

Efectos de sonido: los del juego (`Assets/Audio/SFX`, `SonidosJuice`) o packs CC0 (Kenney, Freesound CC0). El audio final normalizado a unos −14 LUFS, sin picos que saturen.

## 6. Cómo trabajar

1. **Investiga**: lee los documentos, recorre el código y la escena, y haz capturas de cada zona, jefe y bicho para saber qué tienes.
2. **Concepto**: escribe en `Docs/Trailer/concepto.md`:
   - La idea central del tráiler, el "gancho" único para este juego (por ejemplo, jugar con la escala: lo enorme frente a lo diminuto).
   - La música elegida y su licencia.
   - El **guion plano a plano**, con tiempos ajustados a la música.
   - Qué consejos de Alva aplica cada parte y dónde rompes una regla a propósito.
3. **Graba** las tomas en Unity con el Modo Trailer y Unity Recorder: cámaras cinemáticas con Cinemachine/Timeline, gameplay programado y las escenas épicas. El código para grabar va en una carpeta propia (`Assets/Trailer/Editor/` o similar). **No cambies el gameplay del juego ni guardes la escena modificada.**

   **Todo el gameplay lo "juegas" tú por código**, porque nadie va a jugar. Construye un **piloto automático** solo para grabar:
   - Que mueva, haga saltar, planear, golpear, bloquear y usar armas al personaje a través de su propio controlador y sus animaciones. Estudia `PlayerController` y `Controles` para ver cómo entra el input.
   - Teletransportes a cada zona, la hora del día que quede mejor, enemigos y jefes colocados donde la cámara los luce.
   - Para las peleas, invulnerabilidad del jugador y la vida de los jefes ajustada, de modo que la pelea dure lo justo para la toma.

   Coreografía cada toma como un director, repite hasta que salga bien y quédate con las mejores. Nada de esto debe quedar activo en el juego normal.
4. **Monta** el tráiler con la herramienta que elijas, al ritmo de la música: textos cortos, transiciones, sonido y la pantalla final con el título, el logo de PARADOX PIXEL y la llamada a la acción.
5. **Revísalo como lo vería alguien en Steam**: mira tus propios fotogramas (watch-video, o ffmpeg + leer imágenes). Comprueba que en los primeros 3 s se entiende "soy diminuto en un mundo gigante", que cada texto se lee a tiempo y que los cortes caen en la música. **Haz al menos dos pasadas de corrección** antes de darlo por terminado, y sé honesto contigo mismo como lo sería Alva. Nadie va a revisarlo antes que tú: tú eres el control de calidad.
6. **Entrega.**

## 7. Entregables

- **`Docs/Trailer/salida/beyond-small_trailer_1080p60.mp4`**: tráiler principal, 1920×1080, 60 fps, H.264 + AAC, entre 40 s y 1:30.
- **Opcional, si suma**: un corte corto de 15-20 s para redes y/o una versión vertical 9:16.
- **`Docs/Trailer/concepto.md`**: concepto, guion final con tiempos y decisiones.
- **`Docs/Trailer/CREDITOS.md`**: música, efectos, fuentes y recursos externos, con autor, licencia y URL.
- Los **proyectos fuente** (composición de HyperFrames, scripts de grabación, etc.), para poder rehacerlo cambiando una línea.
- Un **informe final** en el chat: qué hiciste, por qué, qué consejos de Alva aplicaste, dónde los rompiste y qué cambiarías con más tiempo.

## 8. Reglas del repositorio

- **Nunca crees ramas**: todo en `main`. **No hagas commit ni push**: lo revisaré y lo subiré yo cuando vuelva.
- **No subas** `Docs/Videos/` ni los videos renderizados ni las tomas en bruto (son pesados): añádelos a `.gitignore` si hace falta.
- Código y comentarios en **español sin acentos**, como el resto del proyecto.
- Todo recurso externo tiene que tener licencia válida y estar acreditado.
- El Modo Trailer y el juego tienen que quedar **exactamente igual** al terminar: restaura la escena, los ajustes y las cámaras.

Ahora sí: haz el mejor tráiler indie que este juego pueda tener. Que se note que lo pensó alguien con criterio, no una plantilla.
