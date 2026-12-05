# WordRunner — Corredor de Palabras (avance 50 %)

Plataformas 2D en **Unity 6000.3.26f1** (6.3 LTS) + URP 2D. El jugador recoge palabras en inglés (A1–A2) y arma oraciones; un analizador las valida contra **patrones gramaticales** con programación dinámica (Damerau-Levenshtein), no por comparación literal.

Esta entrega cubre **mi parte (núcleo jugable, analizador e integración)**. Todo funciona de punta a punta y está verificado con **83 pruebas EditMode y 26 PlayMode** (más 4 de capturas opcionales), incluida una partida completa del Level_01 simulada. Con los compañeros A y B integrados (catálogo, HUD, feedback, menús, XP y pausa) el detalle está en las secciones 10-14.

| Inicio del nivel 1 | Zona central del nivel 1 |
|---|---|
| ![](Docs/Screenshots/level_01_a.png) | ![](Docs/Screenshots/level_01_b.png) |

---

## 1. Cómo ejecutar el proyecto (guía para el equipo)

### 1.1 Requisitos
- **Git** (o GitHub Desktop).
- **Unity Hub** con el editor **Unity 6000.3.26f1** exactamente (Hub → *Installs* → *Install Editor* → *Archive* si no aparece en la lista). Usar otra versión modifica `ProjectSettings` y los paquetes, y genera conflictos.
- Conexión a internet la primera vez (Unity descarga los paquetes de `Packages/manifest.json`).

### 1.2 Clonar y abrir
```powershell
git clone https://github.com/Chalo2405/TrabajoFinalVideojuegos.git
```
1. Unity Hub → **Projects → Add → Add project from disk** → elige la carpeta `TrabajoFinalVideojuegos`.
2. Ábrelo con **6000.3.26f1**. La **primera apertura tarda entre 5 y 15 minutos**: Unity regenera la carpeta `Library` (no se sube al repo) y descarga los paquetes. Es normal.
3. Si pregunta por *Safe Mode* o *Input System backends*, elige **Ignore / Yes**. No debería aparecer ningún error en la consola.

### 1.3 Jugar
1. En la ventana *Project* abre `Assets/_WordRunner/Scenes/Bootstrap.unity`.
2. Pulsa **Play**. Bootstrap carga `MainMenu` (ya está guardada y en Build Settings); desde ahí **Jugar** abre el primer nivel pendiente. Si `MainMenu` no existiera, iría directo al **Level_01**.
3. Para probar solo el juego abre `Gameplay.unity` y pulsa Play (carga el Level_01).
4. Al terminar el nivel aparece la pantalla de resultados (estrellas, XP, monedas) con **Siguiente nivel** / **Reintentar** / **Menú**. Las escenas aisladas `UI_Feedback_Test` (F1-F6) y `Progression_Test` (F7-F9) se abren desde el Project y se prueban con Play (sección 12).

### 1.4 Ejecutar las pruebas
*Window → General → Test Runner* → pestaña **EditMode** → *Run All* (83 pruebas) y pestaña **PlayMode** → *Run All* (26 pruebas y 4 omitidas a propósito: son las capturas de pantalla). Todas deben salir en verde. Las pruebas de interfaz usan un perfil aislado (claves `wr.test.*`) y no tocan tus preferencias reales.

### 1.5 Si algo no funciona
| Síntoma | Solución |
|---|---|
| Errores de compilación de paquetes al abrir | Cierra Unity, borra la carpeta `Library` y vuelve a abrir. |
| Texto rosa o sin fuente | *Window → TextMeshPro → Import TMP Essential Resources*. |
| Escenas vacías o prefabs rotos | Asegúrate de haber abierto con 6000.3.26f1 y de tener los `.meta` (no los borres nunca). |
| No responde el teclado | *Edit → Project Settings → Player → Active Input Handling* = **Input System Package (New)** y reinicia Unity. |

### 1.6 Reglas para trabajar en equipo
- Trabaja en una **rama propia** (`git checkout -b feature/hud`) y une con *Pull Request*.
- Cada uno en **sus propias escenas y prefabs** (A y B: HUD, menús y progresión). No edites `Gameplay.unity` a la vez que otro compañero.
- Sube siempre el `.meta` junto con su archivo. El `.gitignore` ya excluye `Library/`, `Temp/`, `Logs/`, `UserSettings/` y los `.csproj`/`.sln`.
- **No ejecutes *WordRunner → Construir todo*** salvo que quieras regenerar el contenido: sobrescribe prefabs, mapas y escenas.
- Los sistemas se comunican **solo por `GameEvents`** (sección 6).

| Acción | Teclado | Gamepad |
|---|---|---|
| Moverse | A/D o ←/→ | Stick izq. / D-pad |
| Saltar (mantener = más alto) | Espacio / K | A (South) |
| Enviar oración | Enter / E | Y (North) |
| Descartar última palabra | Backspace / Q | X (West) |
| Pausa | Esc / P | Start |
| Mostrar/ocultar Debug HUD | F1 | — |

> Los assets generados (sprites, sonidos, prefabs, niveles, escenas) ya están en el repositorio. **No hace falta** ejecutar el constructor, salvo que quieras regenerarlos.

### 1.7 Estado de los requisitos funcionales (avance 50 %)

| RF | Requisito | Estado | Dónde está (principal) |
|---|---|---|---|
| 1 | Control de plataformas (buffer, coyote, animaciones) | ✅ Completo | `Scripts/Player/PlayerController.cs`, `PlayerAnimationController.cs` |
| 2 | Niveles definidos por datos | ✅ Completo | `Scripts/Levels/LevelData.cs`, `LevelLoader.cs` |
| 3 | Analizador de oraciones por patrones | ✅ Completo | `Scripts/Words/Analysis/` |
| 4 | Catálogo ≥ 250 palabras y ≥ 100 oraciones | ✅ Completo (253 / 102) | `Data/Catalog/Resources/Catalog/*.json`, `Words/CatalogValidator.cs` |
| 7 | XP, niveles y economía con Observer | ✅ Completo | `Scripts/Progression/` + vistas en `Scripts/UI/` |
| 8 | Object pooling | ✅ Palabras y partículas | `Scripts/Core/ComponentPool.cs`, `ParticlePool.cs` |
| 9 | Retroalimentación multimodal por tipo de error | ✅ Completo | `Scripts/UI/FeedbackManager.cs`, `SentenceHUD.cs` |
| 14 | Menús navegables con teclado y mando | ✅ (Perfil y Logros con diseño "Próximamente") | `Scripts/UI/MainMenuController.cs`, `PauseMenu.cs`… |
| 15 | Guardado versionado y robusto | ✅ Progreso y economía | `Scripts/Progression/JsonFileProgressStore.cs` |
| 5, 6, 10, 11, 12, 13 | Modelo de dominio, dificultad dinámica, TTS, logros, panel MCER, Audio Mixer | ⏳ Entrega final | — |

**RF8 (pooling):** `ComponentPool<T>` reutiliza objetos en vez de `Instantiate/Destroy`. `LevelLoader` saca las palabras de una reserva creada una vez y las devuelve al terminar cada oración; `ParticlePool` hace lo mismo con los estallidos de partículas (vuelven solos a la reserva con `OnParticleSystemStopped`). Los obstáculos ya vienen colocados en el mapa del nivel (no se crean en tiempo de juego), pero el pool es genérico y sirve igual para ellos.

**RF15 (guardado):** archivo `wordrunner_save.json` en `Application.persistentDataPath` con `version` y `checksum` (SHA-256). Se escribe en `.tmp` y se reemplaza el real con `File.Replace` dejando `.bak`; si el principal está dañado se carga el respaldo, y si no hay nada se empieza de cero (migrando lo que hubiera en PlayerPrefs). Guarda en cada recompensa. Ya reserva campos para logros y modelo de dominio.

---

## 2. Estructura

```
Assets/_WordRunner/
  Scripts/
    Core/        Contrato compartido (enums, modelos, GameEvents), InputHub, paleta, tweens, ScreenFader
    Player/      PlayerController, PlayerMovementConfig (SO), PlayerAnimationController, PlayerHealth
    Words/       WordCatalog (+IWordRepository), WordPickup, SentenceBuilder
      Analysis/  GrammarPattern, GrammarPatternLibrary, PatternAligner, SentenceAnalyzer, AgreementRules, SpanishHints
    Levels/      LevelData (SO), LevelCatalog, LevelLoader, LevelMap, GameManager, SceneFlow, Bootstrap,
                 ExitDoor, Checkpoint, Hazard, MovingPlatform, ParallaxLayer, CameraShaker, GameplayAudio, StarCalculator
    UI/          HUD y feedback (SentenceHUD, WordChip, FeedbackManager...), menús (MainMenuController, MenuManager, widgets...),
                 progresión visual (XPHud, LevelUpBanner, LevelCompleteScreen), PauseMenu, UITheme, DebugEventTrigger;
                 DebugHUD (temporal, OnGUI; ya no se usa en Gameplay)
    Progression/ XPSystem, RewardEconomy, RewardCalculator, ProgressionManager, ProgressionConfig, IProgressStore (PlayerPrefs)
    Editor/      Constructor automático (menú WordRunner) y captura de vista previa
  Data/Catalog/Resources/Catalog/  words.json (182 palabras), sentences.json (65 oraciones, 6 patrones)
  Data/Levels/                     Level_01.asset, Level_02.asset, PlayerMovementConfig
  Resources/Input/                 WordRunnerControls.inputactions (mapas Player y UI)
  Resources/Levels/                LevelCatalog.asset
  Art/Generated, Audio/Generated   Arte y sonido placeholder generados por código
  Art/Tiles, Art/Animation         RT_Ground (Rule Tile), T_Platform, clips y Animator del jugador
  Prefabs/                         Player, WordPickup, Checkpoint, ExitDoor, Obstacles/*, FX/*, Levels/*_Map
  Scenes/                          Bootstrap, MainMenu, Gameplay, UI_Feedback_Test, Progression_Test
  Settings/                        URP 2D (UniversalRP, Renderer2D), PP_Gameplay (Bloom + Vignette), M_Particles
  Prefabs/UI                       MenuButton, SliderRow, ToggleRow, SpinnerRow, LevelCard, WordChip
  Resources/UI, Resources/Progression  UITheme, sprites de UI (PNG), ProgressionConfig
  Art/Fonts, Audio/Kenney          Fredoka Bold (OFL) y carpeta de los sonidos de Kenney (ver sección 13)
  Tests/EditMode, Tests/PlayMode
```

Ensamblados: `WordRunner.Runtime` (todo `Scripts/` salvo Editor), `WordRunner.Editor`, `WordRunner.Tests.EditMode`, `WordRunner.Tests.PlayMode`. Los scripts nuevos de B y C en `Scripts/UI` o `Scripts/Progression` entran solos en `WordRunner.Runtime`.

---

## 3. Montaje en el Editor (qué hay y cómo se arma a mano)

El menú **WordRunner → Construir todo** hace todo esto automáticamente. Así se arma a mano, por si hay que tocar algo:

### 3.1 Configuración del proyecto
- **Project Settings → Editor**: Asset Serialization = *Force Text*, Version Control = *Visible Meta Files*, Default Behaviour Mode = 2D.
- **Graphics / Quality**: Render Pipeline = `Settings/UniversalRP` (usa `Renderer2D`, HDR activado).
- **Player → Active Input Handling** = *Input System Package (New)*.
- **Tags and Layers**: 6 `Ground`, 7 `Player`, 8 `Pickup`, 9 `Hazard`, 10 `CameraBounds`. En **Physics 2D** la capa `CameraBounds` no colisiona con nada.

### 3.2 Player (`Prefabs/Player.prefab`, capa Player, tag Player)
| Objeto | Componentes / valores |
|---|---|
| Player (raíz) | Rigidbody2D (Dynamic, Gravity Scale 0, Freeze Rotation Z, Interpolate, Continuous, material `NoFriction`), CapsuleCollider2D (0.62×0.86, offset 0/0.43), **PlayerController** (Config = `PlayerMovementConfig`), **PlayerAnimationController** (Animator, Visual, Dust), **PlayerHealth** |
| Visual | SpriteRenderer (Order 20), Animator (`Art/Animation/Player.controller`) |
| Dust | ParticleSystem (emisión 0; se dispara por código) |
| PlayerLight | Light2D Point (cálida) |

`PlayerMovementConfig` → **Ground Layers = Ground**. Pivote de los sprites del jugador en los pies.
Animator: parámetros `Speed`, `VelY`, `Grounded`, `Land`, `Hurt`; estados Idle, Run, Jump, Fall, Land, Hurt (Any State → Hurt).

### 3.3 WordPickup (`Prefabs/WordPickup.prefab`, capa Pickup)
Raíz: BoxCollider2D **Is Trigger** + **WordPickup**. Hijo `Visual` con `Bubble` (SpriteRenderer Sliced, material Sprite-Unlit), `Label` (TextMeshPro 3D), `Glow` (Light2D) y `Sparkles` (partículas). En el Inspector: Collect Burst Prefab = `FX/CollectBurst`, clips `sfx_pickup` / `sfx_reject`.

### 3.4 Obstáculos y objetos
- **Spikes**: SpriteRenderer + BoxCollider2D trigger + **Hazard** (capa Hazard).
- **KillZone**: BoxCollider2D trigger ancho bajo el nivel + **Hazard** (*Instant Respawn* ✔).
- **MovingPlatform**: Rigidbody2D Kinematic + BoxCollider2D + **MovingPlatform** (Travel, Speed). Capa Ground.
- **Checkpoint**: trigger + **Checkpoint** (sprites off/on, Light2D, partículas).
- **ExitDoor**: trigger + **ExitDoor** (sprites cerrada/abierta, Light2D roja→verde, partículas, AudioSource).

### 3.5 Mapa de nivel (`Prefabs/Levels/Level_0X_Map.prefab`)
Raíz con **LevelMap** (Player Start, Exit Door, Camera Bounds, Word Container, Preview Level):
- `Grid/Ground`: Tilemap pintado con **RT_Ground** (Rule Tile: hierba si no hay suelo arriba) + TilemapCollider2D (*Composite Operation = Merge*) + Rigidbody2D Static + CompositeCollider2D (Polygons). Capa Ground.
- `Grid/Platforms`: Tilemap con **T_Platform** + TilemapCollider2D (*Used By Effector*) + PlatformEffector2D (One Way). Capa Ground.
- `Background`: 4 SpriteRenderers *Tiled* con **ParallaxLayer** (cielo 1.0, montañas 0.85, colinas 0.65, árboles 0.4).
- `Lights`: Light2D Global (0.38, azulada) + faroles con Light2D Point cálida y halo volumétrico.
- `Hazards`, `Gameplay` (checkpoints, PlayerStart, ExitDoor, Words), `Decoration`.
- `CameraBounds`: PolygonCollider2D trigger (capa CameraBounds) para el Confiner.

### 3.6 Escena Gameplay
| Objeto | Componentes |
|---|---|
| Main Camera | Camera ortográfica (size 6), **CinemachineBrain**, *Post Processing* ✔ |
| CM PlayerCamera | **CinemachineCamera** + **PositionComposer** (Dead Zone 0.12×0.18, Lookahead 0.35 s ignorando Y, Damping 0.6/0.45) + **Confiner2D** + **ImpulseListener** |
| Global Volume | Volume global con `PP_Gameplay` (Bloom 0.9 / umbral 0.8, Vignette 0.22) |
| Player | instancia del prefab |
| Systems/GameManager | **GameManager** (Sentence Builder) |
| Systems/SentenceBuilder | **SentenceBuilder** (Max Words 8, Check Agreement ✔) |
| Systems/LevelLoader | **LevelLoader** (Default Level = Level_01, GameManager, Player, Virtual Camera, Confiner, Music Source, WordPickup prefab) |
| Systems/GameplayAudio | AudioSource + **GameplayAudio** (clips) |
| Systems/CameraShaker | **CinemachineImpulseSource** + **CameraShaker** |
| Systems/Music | AudioSource (loop) |
| Systems/DebugHUD | **DebugHUD** |

**Build Settings**: `Bootstrap` (0), `MainMenu` (cuando B la añada), `Gameplay`. *WordRunner → Actualizar Build Settings* las ordena solo.

---

## 4. Crear un nivel nuevo (sin tocar código)

1. Duplica `Prefabs/Levels/Level_02_Map` y edítalo: pinta `Ground` con **RT_Ground** y `Platforms` con **T_Platform**; mueve `PlayerStart`, `ExitDoor`, checkpoints y obstáculos; ajusta el polígono de `CameraBounds`.
2. *Create → WordRunner → Level Data*: id, nombre, nivel MCER, **ids de oraciones** (de `sentences.json`), **spawn points** (al menos nº de palabras + distractores), cantidad de distractores, el prefab del mapa y la música.
3. Asigna el LevelData en *Preview Level* del `LevelMap` para ver los spawn points como gizmos amarillos.
4. Añádelo a `Resources/Levels/LevelCatalog`. Listo: `SceneFlow.LoadLevel(índice)` lo carga.

Para palabras y oraciones nuevas basta con editar los JSON (la prueba `Correct_EveryCatalogSentence_IsAcceptedWithItsOwnWords` avisa si una oración no encaja con su patrón).

---

## 5. El analizador (RF3)

- **Patrones como datos** (`GrammarPatternLibrary`): `"SUBJ Be Determiner Adjective? Noun"`. `?` = opcional, `A|B` = varias categorías, `SUBJ` = macro `Pronoun | Determiner? Noun`. Se expanden a variantes.
- **Alineación** (`PatternAligner`): DP Damerau-Levenshtein (OSA). Inserción = *MissingWord*, borrado = *ExtraWord*, transposición o sustitución por una categoría que existe en otro slot = *WrongOrder*. Slots opcionales cuestan 0.
- **Elección**: primero el patrón del objetivo, luego los demás; gana el de menor costo (empate → objetivo). Descartar una palabra de contenido del objetivo penaliza al elegir.
- **Correcta** si costo 0 + usa los sustantivos/verbos/adjetivos del objetivo + pasa concordancia. Se aceptan variantes: *"He is happy"*, *"A cat is on the table"*.
- **Pistas**: «Falta un verbo después del sujeto», «Sobra la palabra 'blue'», «El adjetivo va antes del sustantivo», «'happy' está fuera de lugar: va después del verbo 'to be'».
- **Concordancia (opcional, activada)**: a/an, I am / you are / he is, -s de tercera persona.
  ⚠️ El contrato no tiene un tipo `Agreement`, así que estos errores salen como **ExtraWord** sobre la palabra mal conjugada, con la pista explicando la forma correcta. Si el equipo añade `SentenceErrorType.Agreement`, solo hay que cambiar `AgreementRules.ErrorType`.

---

## 6. Para los compañeros (A y B): cómo integrarse

Toda la comunicación es por **`GameEvents`** (contrato sin cambios de nombre). Además:

| Necesitas… | Usa |
|---|---|
| Colores oficiales por categoría y estados | `WordRunnerPalette.ForPos(pos)`, `.Correct`, `.Error`, `.Panel`… |
| Nombre en español de una categoría | `WordRunnerPalette.NameEs(pos)` |
| Cambiar de escena con fundido | `SceneFlow.LoadMainMenu()`, `LoadLevel(i)`, `RestartLevel()`, `LoadNextLevel()` |
| Pausar / reanudar desde un botón | `GameManager.Instance.SetPaused(bool)` (lanza `PauseToggled`) |
| Lista de niveles para el menú | `LevelCatalog.Instance.levels` (`displayName`, `cefrLevel`) |
| Acciones de input (UI incluida) | `InputHub.Asset` (mapas `Player` y `UI`) para el `InputSystemUIInputModule` |
| Palabras y oraciones | `WordCatalog.Default` (por id, nivel MCER y tema) |

Eventos clave para el HUD: `TargetSentenceChanged` (null = puerta abierta), `WordCollected`, `WordDiscarded`, `SentenceAnalyzed` (errores con `position` para resaltar casillas), `LevelCompleted`.
Añadido seguro: `GameEvents.ClearAllSubscribers()` se ejecuta al entrar en Play (por si se desactiva Domain Reload). El `DebugHUD` ya no está en `Gameplay` (lo sustituye el HUD de la sección 10).

Preparado para lo que viene: `ISentenceAnalyzer` (modelo de dominio), `IWordRepository` (SQLite), `GameplayAudio` (Audio Mixer), `LevelLoader.SpawnPickup` (object pooling), `XPChanged`/`CoinsChanged` ya en el bus.

---

## 7. Arte y fuentes definitivos (Kenney / Google Fonts)

El arte actual es **placeholder generado por código** (mismo estilo y paleta). Para pasar a Kenney (CC0):
1. Importa *Pixel Platformer* en `Art/Kenney/` con **Pixels Per Unit 16**, **Filter Mode Point**, **Compression None**.
2. Sustituye los sprites en: `RT_Ground` (default + regla de superficie), `T_Platform`, los clips `Art/Animation/Player_*`, y los prefabs (Spikes, Checkpoint, ExitDoor, MovingPlatform, decoración del mapa).
3. Sonidos: reemplaza los clips en `GameplayAudio`, `WordPickup` y `ExitDoor`.
4. Fuentes: descarga **Fredoka** y **Nunito** (OFL) → *Window → TextMeshPro → Font Asset Creator* → asigna Nunito ExtraBold al `Label` del WordPickup.

⚠️ Si vuelves a ejecutar *Construir todo* se **sobrescriben** prefabs, mapas y escenas generados. Después de personalizarlos a mano, no lo vuelvas a ejecutar (o copia antes tus cambios).

---

## 8. Pruebas automáticas

*Window → General → Test Runner* → **EditMode** (83: analizador, patrones, catálogo y su validador, estrellas, progresión, colocación de errores, recursos de UI guardados e importador de Kenney) y **PlayMode** (26 + 4 omitidas: suelo, nivel completo, error, descarte, pinchos, pausa y toda la interfaz: menú, foco, opciones, pausa, feedback, progresión y resultados).

Por línea de comandos (PowerShell):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.26f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults TestResults-Edit.xml
```

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.26f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults TestResults-Play.xml
```

---

## 9. Checklist de pruebas manuales

**Movimiento (RF1)**
- [ ] Acelera y frena suavemente; el giro de dirección es rápido.
- [ ] Salto corto al tocar, salto alto al mantener.
- [ ] Saltar justo después de dejar un borde funciona (coyote time).
- [ ] Pulsar salto un instante antes de aterrizar salta al tocar suelo (jump buffer).
- [ ] La caída es más rápida que la subida; squash al aterrizar, stretch al saltar, polvo.
- [ ] Animaciones Idle (parpadeo), Run, Jump, Fall, Land y Hurt.
- [ ] Se atraviesan las plataformas de madera desde abajo; la plataforma móvil arrastra al jugador.
- [ ] Cámara con dead zone y look-ahead; no se sale de los límites del nivel.
- [ ] Funciona con gamepad.

**Niveles y bucle**
- [ ] Bootstrap → (MainMenu) → Level_01 con fundido.
- [ ] Aparecen las palabras de la oración + 2 distractores, con su color por categoría, flotando y brillando.
- [ ] Al recoger: partículas, sonido y la palabra aparece en el Debug HUD.
- [ ] Backspace/Q devuelve la última palabra a su sitio.
- [ ] Oración correcta → sonido, siguiente oración y nuevas palabras.
- [ ] Oración incorrecta → temblor de cámara, pista en español, las palabras vuelven al mundo y suma un error.
- [ ] Tras 3 oraciones la puerta se abre (luz verde + partículas); al cruzarla aparece el resultado con estrellas.
- [ ] Pinchos y caída al vacío: golpe, fundido y reaparición en el último checkpoint (bandera activada).
- [ ] Pausa congela el juego y el tiempo; "Continuar" reanuda.
- [ ] "Siguiente nivel" carga Level_02 (otro mapa y otras oraciones, sin cambiar código).

**Analizador (prueba en el Level_01)**
- [ ] `I eat an apple` ✔ · `I eat a apple` ✘ (a/an) · `I eat apple an` ✘ (orden)
- [ ] `She is happy` ✔ · `She happy is` ✘ · `She are happy` ✘ (concordancia) · `She is happy fast` ✘ (sobra 'fast')
- [ ] `The cat is on the table` ✔ · `The cat is on table` ✘ (falta artículo) · `The cat on the table` ✘ (falta 'to be')
- [ ] Level_02: `We goes to the park` ✘ (concordancia) · `He run fast` ✘ (-s) · `The teacher reads a new book` ✔

### Limitaciones conocidas (por diseño del requisito)
- El analizador valida **estructura + palabras de contenido**, no significado: *"The table is on the cat"* se acepta porque usa los mismos sustantivos en un orden gramatical válido.
- Los patrones con `[Determiner]` opcional aceptan *"I eat apple"*; si se quiere exigir artículo con sustantivos contables habría que añadir esa regla a `AgreementRules`.

---

---

## 10. Catálogo y HUD de la oración (compañero A: RF4, RF9)

### 10.1 Catálogo (`Resources/Catalog`)
> **Actualización:** el catálogo se amplió a **253 palabras y 102 oraciones** (RF4 completo; ids `w_children`…`w_some` y `s_066`…`s_102`). El validador exige ahora 250 / 100. Las 71 palabras nuevas son A1-A2 de uso común pero **aún no están cruzadas** en `Docs/Catalogo_fuentes.md`. Los conteos de abajo describen la versión anterior.

- `words.json`: **182 palabras** A1-A2 con todas las categorías gramaticales y los temas people, family, food, animals, home, school, colors, weather, daily_routine y places (más otros). Incluye `am/is/are`, verbos en forma base y con `-s`, y los determinantes `a/an/the/my/your` (y `his/her/our/their`).
- `sentences.json`: **65 oraciones** afirmativas (S_BE_ADJ 12, S_BE_NP 10, S_BE_PP 10, S_V 11, S_V_O 12, S_V_PP 10), con 2-4 distractores distintos y plausibles y `translationEs`. Las 18 originales conservan su id.
- **Respaldo de las fuentes:** `Docs/Catalogo_fuentes.md` cruza **cada entrada** con The Oxford 3000 (cobertura completa: 180 de 182; las otras dos, `sofa` y `rabbit`, figuran en el EVP como A2) y con el English Vocabulary Profile (consulta **parcial**, 84 entradas; el resto queda «no consultado»). Del cruce salieron correcciones (`rainy` y `shines` no son A1-A2: sustituidas; 13 niveles ajustados a Oxford) y discrepancias abiertas (`live`, `like`...) documentadas allí.
- **WordRunner → Validar catálogo**: ids duplicados, `wordIds`/`distractorIds` inexistentes, patrón desconocido o secuencia que no cumple el patrón, oraciones que el analizador no acepta, y resumen por nivel, categoría, tema y patrón. Resultado actual: 0 errores, 0 avisos. En batch: `-executeMethod WordRunner.EditorTools.CatalogValidatorWindow.BatchValidate`.

### 10.2 HUD (`SentenceHUD`) y feedback (`FeedbackManager`)
- Chips redondeados por palabra recogida (color de su categoría, pop *ease out back*, fundido al descartar) y panel superior con `translationEs` y la cantidad de casillas. Solo escuchan `WordCollected`, `WordDiscarded`, `TargetSentenceChanged` y `SentenceAnalyzed`.

| Resultado | Qué se ve | Sonido (AudioSource propio) |
|---|---|---|
| Correcta | chips brillan en #2EC4B6, confeti, «Great job!» | acierto |
| WrongOrder | chips mal ubicados tiemblan en rojo + flecha al lugar correcto | swap |
| MissingWord | casilla fantasma parpadeando, con el color de la categoría esperada, en el hueco que falta | grave (`pitch` 0.55) |
| ExtraWord | el chip se tacha y se desvanece | pop (`pitch` 1.4) |

Encima de los chips aparece el `hintEs` de cada error (viñeta naranja = orden, azul = falta, roja = sobra) y se retira a los ~3 s. Los sonidos de acierto/error ya no se duplican con `GameplayAudio` (el constructor los quita de allí) y respetan el volumen de efectos de las opciones (`AudioVolumeBinder`).

![Feedback correcto](Docs/Screenshots/ui_10_feedback_correcto.png) ![Orden](Docs/Screenshots/ui_11_feedback_orden.png)
![Falta](Docs/Screenshots/ui_12_feedback_falta.png) ![Sobra](Docs/Screenshots/ui_13_feedback_sobra.png)

---

## 11. Menús, XP y economía (compañero B: RF14 parcial, RF7)

### 11.1 Progresión (`Scripts/Progression`) y patrón Observer
| Pieza | Papel |
|---|---|
| `ProgressionConfig` (asset en `Resources/Progression`) | XP por oración y por estrella, curva de XP por nivel (`xpFirstLevel` × `xpGrowth`^(nivel-1)), monedas por oración, por nivel y por estrella |
| `XPSystem`, `RewardEconomy` | C# puro, sin MonoBehaviour: los **sujetos** |
| `ProgressionManager` | Escucha `SentenceAnalyzed` y `LevelCompleted`, actualiza los sistemas, guarda y publica `XPChanged`, `PlayerLeveledUp`, `CoinsChanged`. **Nunca referencia la UI**; ignora una finalización repetida |
| `XPHud`, `LevelUpBanner`, `LevelCompleteScreen` (`Scripts/UI`) | Las **vistas**: observadores que solo escuchan eventos |
| `GameEvents` | El **bus**: nadie llama a nadie directamente |

Por defecto: 50 XP y 5 monedas por oración correcta; al completar un nivel, 25 XP por estrella y 20 + 10 por estrella monedas. Persistencia en PlayerPrefs detrás de `IProgressStore` (`ProgressStore.Current`), listo para SQLite.

### 11.2 Menús
- **Menú principal** (`Scenes/MainMenu`): logo «WordRunner» con **Fredoka Bold**, fondo con parallax y palabras flotando; Jugar (primer nivel pendiente), Seleccionar nivel, Perfil, Logros, Opciones y Salir. **Selección de nivel**: tarjetas con nombre, MCER y estrellas; los bloqueados, grises con candado (se desbloquean al completar el anterior). **Opciones**: música, efectos y voz, pantalla completa y resolución (se guardan y se restauran). **Perfil y Logros**: diseño final con «Próximamente».
- **Pausa** (en `Gameplay`): se abre con la acción Pause, publica `PauseToggled`, y ofrece Continuar, Reiniciar, Opciones y Salir al menú. Con el menú abierto el mapa de entrada del juego queda desactivado.
- **Teclado y mando**: `EventSystem` con `InputSystemUIInputModule` enlazado al mapa UI de `InputHub`; cada pantalla tiene `firstSelected`, navegación explícita y foco restaurado al volver; foco visible (escala 1.08 + borde brillante); **Esc** o **B** vuelven.
- **Reutilizables**: `Prefabs/UI` (MenuButton, SliderRow, ToggleRow, SpinnerRow, LevelCard, WordChip) enlazados en `Resources/UI/UITheme`; el código los instancia desde ahí y, si faltan, construye la misma jerarquía. Fundidos con `SceneTransition` (pantallas) y `SceneFlow` (escenas).

![Menú](Docs/Screenshots/ui_01_menu_principal.png) ![Niveles](Docs/Screenshots/ui_02_seleccion_nivel.png)
![Opciones](Docs/Screenshots/ui_03_opciones.png) ![Bloqueado](Docs/Screenshots/ui_05_nivel_bloqueado.png)
![Level up](Docs/Screenshots/ui_20_level_up.png) ![Resultados](Docs/Screenshots/ui_22_resultados_final.png)
![HUD](Docs/Screenshots/ui_30_gameplay_hud.png) ![Pausa](Docs/Screenshots/ui_31_gameplay_pausa.png)

---

## 12. Cómo abrirlo, probarlo y regenerarlo

**Abrir:** Unity **6000.3.26f1**. No hace falta ejecutar ningún constructor: las escenas (`Bootstrap`, `MainMenu`, `Gameplay`, `UI_Feedback_Test`, `Progression_Test`), los prefabs, los assets (`UITheme`, `ProgressionConfig`, fuente Fredoka) y Build Settings ya están guardados.

| Qué probar | Cómo |
|---|---|
| Flujo principal | Abre `Bootstrap` → Play → MainMenu → Jugar → partida → Esc (pausa) → terminar el nivel → resultados |
| Feedback (sin el núcleo) | Abre `UI_Feedback_Test` → Play. **F1** recoger palabra · **F2** descartar · **F3** correcta · **F4** WrongOrder · **F5** MissingWord · **F6** ExtraWord |
| Progresión (sin el núcleo) | Abre `Progression_Test` → Play. **F7** oración correcta · **F8** nivel completado (3 estrellas) · **F9** +100 XP |
| Borrar el progreso real | *Edit → Clear All PlayerPrefs* (las pruebas automáticas nunca lo tocan) |

**Regenerar** (solo si hace falta; en el menú *WordRunner → UI*): 1 `UI_Feedback_Test` · 2 HUD y feedback en Gameplay · 3 `MainMenu` · 4 `Progression_Test` · 5 progresión y pausa en Gameplay · 6 assets de progresión y tema · 7 sprites y prefabs de UI · 8 asignar sonidos de Kenney · 9 fuente TMP de Fredoka · 10 **integración completa** (todo lo anterior; por línea de comandos `-executeMethod WordRunner.EditorTools.BatchIntegration.Run`) · 11 importar sonidos de Kenney (.zip). La integración completa **no** regenera mapas, prefabs de jugabilidad ni `Gameplay` desde cero: solo le añade lo que falte. *Construir todo* sí reconstruye `Gameplay`, pero vuelve a integrar HUD, feedback, progresión y pausa.

---

## 13. Recursos externos, fuentes y licencias

| Recurso | Origen | Licencia | Estado |
|---|---|---|---|
| **Fredoka Bold** (`Art/Fonts`) | Google Fonts, `ofl/fredoka` (https://github.com/google/fonts/tree/main/ofl/fredoka); instancia estática `wght=700` del archivo variable | SIL OFL 1.1 (`Art/Fonts/OFL-Fredoka.txt`) | Importada, TMP Font Asset generado y usado por el logo y los títulos. Detalle en `Art/Fonts/LEEME.md` |
| **Kenney Interface Sounds / Impact Sounds** | https://kenney.nl/assets/interface-sounds y `/impact-sounds` | CC0 1.0 | **Pendiente de importar** (ver `Audio/Kenney/LEEME.md`); mientras tanto se usan los `sfx_*.wav` generados |
| The Oxford 3000™ by CEFR level | Oxford University Press (PDF oficial de oxfordlearnersdictionaries.com) | © OUP | Solo se consultó para verificar el catálogo (`Docs/Catalogo_fuentes.md`); no se incluye en el juego |
| English Vocabulary Profile | Cambridge University Press & Assessment (englishprofile.org) | Uso personal y académico no comercial | Solo consulta para verificar el catálogo; atribución en `Docs/Catalogo_fuentes.md` |
| Nunito ExtraBold (texto y palabras de la guía visual) | — | OFL | **No importada**: el campo *Body Font* del `UITheme` sigue vacío (fuente por defecto de TMP) |

---

## 14. Resultados verificados y pendientes

**Verificado en Unity** (6000.3.23f1, sobre una copia aislada del proyecto, con compilación sin errores ni avisos, escenas generadas y guardadas, y tests ejecutados en sesiones nuevas del editor):
- **EditMode: 83 de 83** (analizador, catálogo y validador, progresión, colocación de errores, recursos de UI y escenas guardadas, importador de Kenney).
- **PlayMode: 26 pasan, 0 fallan, 4 omitidas** (las capturas, que solo corren con `WR_SHOTS_DIR`). Incluye: Bootstrap → MainMenu, logo con Fredoka, EventSystem único con `InputSystemUIInputModule`, orden del foco con vuelta, foco 1.08, `firstSelected` por pantalla y retorno con Esc con el foco restaurado, selección de nivel (nombre, MCER, estrellas, candado y nivel bloqueado que no inicia), Jugar → Gameplay, opciones guardadas y restauradas, volumen de música/efectos/voz sobre fuentes de prueba, integración de Gameplay (sin DebugHUD, un solo EventSystem), HUD de oración, pausa (acción Pause, `PauseToggled`, entradas del juego bloqueadas, Continuar/Reiniciar/Opciones/Salir), pantalla de resultados (Siguiente/Reintentar/Menú), `GameManager` completa el nivel una sola vez, y las escenas aisladas con F1-F6 y F7-F9 (recompensas = lo mostrado, oración incorrecta sin premio, finalización duplicada ignorada), además de las 6 pruebas de jugabilidad existentes.
- **Revisión visual** con capturas reales de cada pantalla (carpeta `Docs/Screenshots`).

**Pendiente o no verificado**
- Ejecutar todo con **6000.3.26f1**: en la máquina de trabajo solo estaba instalada 6000.3.23f1 (misma serie 6000.3). `ProjectSettings/ProjectVersion.txt` y `packages-lock.json` no se modificaron.
- **Sonidos de Kenney**: sin importar (sección 13).
- **Gamepad físico**: no había mando; se verificó que las acciones UI tienen sus bindings de mando (D-pad, stick, A, B, Start) y la navegación por eventos, no una pulsación real del mando.
- **Salir**: en el Editor detiene el Play; la rama `Application.Quit()` requiere un build.
- **Voz**: aún no hay diálogos grabados; el control se verificó con una fuente de prueba.
- **EVP**: cobertura parcial (ver `Docs/Catalogo_fuentes.md`).
- Nunito ExtraBold sin importar; el Audio Mixer sigue pendiente (los volúmenes se aplican con `AudioVolumeBinder`).
