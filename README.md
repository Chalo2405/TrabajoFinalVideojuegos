# WordRunner — Corredor de Palabras (avance 50 %)

Plataformas 2D en **Unity 6000.3.26f1** (6.3 LTS) + URP 2D. El jugador recoge palabras en inglés (A1–A2) y arma oraciones; un analizador las valida contra **patrones gramaticales** con programación dinámica (Damerau-Levenshtein), no por comparación literal.

Esta entrega cubre **mi parte (núcleo jugable, analizador e integración)**. Todo funciona de punta a punta y está verificado con **33 pruebas EditMode + 6 PlayMode** (incluida una partida completa del Level_01 simulada).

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
2. Pulsa **Play**. Bootstrap carga `MainMenu` si existe (escena del compañero B); si no, va directo al **Level_01**.
3. Para probar solo el juego abre `Gameplay.unity` y pulsa Play (carga el Level_01).
4. Al terminar el nivel, el Debug HUD (arriba a la izquierda) muestra las estrellas y los botones **Siguiente nivel** / **Reintentar**.

### 1.4 Ejecutar las pruebas
*Window → General → Test Runner* → pestaña **EditMode** → *Run All* (33 pruebas) y pestaña **PlayMode** → *Run All* (6 pruebas). Todas deben salir en verde.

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
    UI/          SentenceHUD, WordChip, FeedbackManager, UIConfetti, UIKit, ErrorPlacement, DebugEventTrigger (HUD y feedback);
                 DebugHUD (temporal, OnGUI; ya no se usa en Gameplay)
    Progression/ (vacía: compañeros)
    Editor/      Constructor automático (menú WordRunner) y captura de vista previa
  Data/Catalog/Resources/Catalog/  words.json (183 palabras), sentences.json (65 oraciones, 6 patrones)
  Data/Levels/                     Level_01.asset, Level_02.asset, PlayerMovementConfig
  Resources/Input/                 WordRunnerControls.inputactions (mapas Player y UI)
  Resources/Levels/                LevelCatalog.asset
  Art/Generated, Audio/Generated   Arte y sonido placeholder generados por código
  Art/Tiles, Art/Animation         RT_Ground (Rule Tile), T_Platform, clips y Animator del jugador
  Prefabs/                         Player, WordPickup, Checkpoint, ExitDoor, Obstacles/*, FX/*, Levels/*_Map
  Scenes/                          Bootstrap, Gameplay
  Settings/                        URP 2D (UniversalRP, Renderer2D), PP_Gameplay (Bloom + Vignette), M_Particles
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

*Window → General → Test Runner* → **EditMode** (33: analizador, patrones, catálogo, estrellas) y **PlayMode** (6: suelo, nivel completo, error, descarte, pinchos, pausa).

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

## 10. HUD de la oración, feedback y catálogo ampliado (RF4 parcial, RF9)

### 10.1 Catálogo (`Resources/Catalog`)
- `words.json`: 183 palabras A1-A2 (todas las categorías gramaticales; temas people, family, food, animals, home, school, colors, weather, daily_routine, places y otros). Incluye `am/is/are`, verbos en forma base y con `-s`, y los determinantes `a/an/the/my/your/his/her/our/their`.
- `sentences.json`: 65 oraciones afirmativas (S_BE_ADJ 12, S_BE_NP 10, S_BE_PP 10, S_V 11, S_V_O 12, S_V_PP 10), cada una con 2-4 distractores y `translationEs`. Las 18 originales conservan su id (los niveles dependen de ellas).
- **WordRunner → Validar catálogo** abre una ventana con el resumen (por nivel, categoría, tema y patrón) y la lista de errores/avisos: ids duplicados, `wordIds`/`distractorIds` inexistentes, oraciones que no cumplen la secuencia de su `patternId` y oraciones que el analizador no acepta. En modo batch: `-executeMethod WordRunner.EditorTools.CatalogValidatorWindow.BatchValidate`.
- Los niveles y las palabras de nivel A2 (`level`) siguen la clasificación del Oxford 3000 / English Vocabulary Profile; conviene revisarlas con la lista oficial antes de la entrega final.

### 10.2 HUD (`Scripts/UI/SentenceHUD`)
- Abajo al centro: un chip redondeado por palabra recogida, con el color de su categoría. Entra con *pop* (ease out back) y sale con fundido al descartar.
- Arriba al centro: panel con la pista (`translationEs`) y un punto por casilla (se colorean al recoger palabras). Con `TargetSentenceChanged(null)` muestra «¡Puerta abierta!».
- Solo escucha `WordCollected`, `WordDiscarded`, `TargetSentenceChanged` y `SentenceAnalyzed`. La interfaz se crea por código al iniciar (no hay prefab que mantener).

### 10.3 Feedback (`Scripts/UI/FeedbackManager`)
| Resultado | Qué se ve | Sonido (AudioSource propio) |
|---|---|---|
| Correcta | chips brillan en #2EC4B6, confeti, «Great job!» | acierto |
| WrongOrder | chips mal ubicados tiemblan en rojo + flecha al lugar correcto | swap |
| MissingWord | casilla fantasma parpadeando con el color de la categoría esperada | grave |
| ExtraWord | el chip se tacha y se desvanece | pop |

Encima de los chips aparece el `hintEs` de cada error y se retira a los ~3 s. Cada categoría de sonido tiene su `AudioSource` (campos `success`, `swap`, `missing`, `extra`): al añadir el Audio Mixer basta con asignar su *Output*. Los clips actuales son los generados del proyecto; para usar los de Kenney (Interface Sounds / Impact Sounds) se arrastran a esos mismos campos.

### 10.4 Cómo montarlo
- **WordRunner → UI → 1. Construir escena UI_Feedback_Test**: crea `Scenes/UI_Feedback_Test.unity`. Play y teclas **F1** recoger palabra · **F2** descartar · **F3** correcta · **F4** WrongOrder · **F5** MissingWord · **F6** ExtraWord (F3-F6 montan solas una oración de ejemplo).
- **WordRunner → UI → 2. Añadir HUD y feedback a Gameplay**: añade `HUD_Canvas` a `Gameplay.unity`, quita el `DebugHUD` y silencia los clips de acierto/error de `GameplayAudio` (para que no suenen dos veces). *Construir todo* ya lo hace al regenerar la escena.
- `DebugEventTrigger` solo va en escenas de prueba (F1 también oculta el `DebugHUD`).

### 10.5 Pruebas
EditMode: `CatalogContentTests` (tamaños, cobertura, validador) y `FeedbackPlacementTests` (a qué chip apunta cada error del analizador). Manual: en `UI_Feedback_Test` comprobar los 4 tipos de feedback y que el mensaje desaparece a los ~3 s; en `Gameplay` jugar el Level_01 con errores de orden, falta y sobra.

---

## 11. Menús, XP y economía (RF14 parcial, RF7)

### 11.1 Progresión (`Scripts/Progression`) y patrón Observer
| Pieza | Papel |
|---|---|
| `ProgressionConfig` (asset en `Resources/Progression`) | XP por oración y por estrella, curva de XP por nivel (`xpFirstLevel` × `xpGrowth`^(nivel-1)), monedas por oración, por nivel y por estrella |
| `XPSystem`, `RewardEconomy` | C# puro, sin MonoBehaviour: los **sujetos** |
| `ProgressionManager` | Escucha `SentenceAnalyzed` y `LevelCompleted`, actualiza los sistemas y publica `XPChanged`, `PlayerLeveledUp`, `CoinsChanged`. **Nunca referencia la UI** |
| `XPHud`, `LevelUpBanner`, `LevelCompleteScreen` (`Scripts/UI`) | Las **vistas**: observadores que solo escuchan eventos |
| `GameEvents` | El **bus**: nadie llama a nadie directamente |

Recompensas por defecto: 50 XP y 5 monedas por oración correcta; al completar el nivel, 25 XP por estrella y 20 + 10 por estrella monedas. El progreso (XP, nivel, monedas y estrellas por nivel) se guarda en PlayerPrefs detrás de `IProgressStore` (`ProgressStore.Current`), listo para cambiarlo a SQLite.

### 11.2 Menús (`Scenes/MainMenu`)
- Menú principal: logo «WordRunner», fondo con parallax (3 capas de colinas) y palabras de colores flotando; Jugar (primer nivel pendiente), Seleccionar nivel, Perfil, Logros, Opciones y Salir.
- Selección de nivel: tarjeta por nivel (nombre, MCER, estrellas). Un nivel se desbloquea al completar el anterior; los bloqueados se ven en gris con candado.
- Opciones: volumen de música, efectos y voz, pantalla completa y resolución (PlayerPrefs, `OptionsStore`). `AudioVolumeBinder` aplica los volúmenes a los `AudioSource` hasta que exista el Audio Mixer.
- Perfil y Logros: diseño final con el contenido «Próximamente».
- Pausa (en `Gameplay`): Continuar, Reiniciar, Opciones y Salir al menú. Se abre al recibir `PauseToggled` y continúa con `GameManager.SetPaused(false)`.
- Teclado y mando: `EventSystem` con `InputSystemUIInputModule` enlazado al mapa UI de `InputHub`; cada pantalla tiene su `firstSelected` y navegación explícita; foco visible (escala 1.08 y borde brillante); volver con **Esc** o **B**.
- Fuentes y sonidos de UI se cambian en `Resources/UI/UITheme` (Fredoka/Nunito y Kenney cuando estén importados). Los fundidos usan `SceneTransition` (pantallas) y `SceneFlow` (escenas).

### 11.3 Cómo montarlo
- **WordRunner → UI → 3. Construir escena MainMenu** (la añade a Build Settings; Bootstrap ya salta a ella).
- **WordRunner → UI → 4. Construir escena Progression_Test**: Play y teclas **F7** oración correcta · **F8** nivel completado (3 estrellas) · **F9** +100 XP.
- **WordRunner → UI → 5. Añadir progresión y pausa a Gameplay** (*Construir todo* ya lo hace). Crea los assets `ProgressionConfig` y `UITheme` si faltan (paso 6).
- Para volver a empezar de cero: *Edit → Clear All PlayerPrefs*.

### 11.4 Pruebas
EditMode: `ProgressionTests` (XP, subidas de nivel, economía, recompensas, almacén). Manual: en `Progression_Test` comprobar barra suave, conteo de monedas, banner LEVEL UP al llegar a 100 XP y estrellas una por una con F8; en `MainMenu` recorrer todo solo con teclado y con mando, y comprobar que Esc/B vuelven atrás; en `Gameplay` pausar con Esc, abrir Opciones, volver con Esc/B y terminar el nivel.
