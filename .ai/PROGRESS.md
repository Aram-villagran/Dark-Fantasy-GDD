# PROGRESS.md — Estado real del proyecto

> Última actualización: 2026-12-05 (ver "Moralidad en combate — Tarea 1" al final)
> Motor: Unity 6 (`6000.6.0f1`), URP 2D, C#

## Resumen

El proyecto es un **vertical slice técnico en progreso**. Ya existen la estructura de carpetas, los scripts base, el movimiento 8-direccional con dash y las escenas generadas por `DevSetup`. Falta la prueba jugable en Unity, el commit de la rebanada y el merge a `main`.

## Inventario real

### Carpetas creadas

```
Assets/
├── Art/
│   ├── Characters/      (contiene TestCharacter.png)
│   ├── Environments/    (vacía)
│   ├── Props/           (vacía)
│   ├── UI/              (vacía)
│   └── VFX/             (vacía)
├── Audio/
│   ├── Ambient/         (vacía)
│   ├── Music/           (vacía)
│   └── SFX/             (vacía)
├── Data/                (contiene Player/DefaultPlayerMovement.asset)
├── Prefabs/             (vacía)
├── Scenes/
│   ├── Boot/            (contiene Boot.unity)
│   ├── Camp/            (vacía)
│   ├── Levels/          (contiene TestLighting.unity)
│   ├── UI/              (vacía)
│   └── SampleScene.unity
├── Scripts/
│   ├── Camp/            (vacía)
│   ├── Combat/          (vacía)
│   ├── Core/            (GameManager.cs, PersistentSingleton.cs)
│   ├── Editor/          (DevSetup.cs)
│   ├── Inventory/       (PlayerInventory.cs)
│   ├── Morality/        (vacía)
│   └── Utils/           (vacía)
├── Settings/            (URP 2D, Input System, perfiles por defecto)
├── ThirdParty/          (vacía)
└── Welcome/             (contenido de la plantilla 2D de Unity)
```

### Scripts base (4)

| Archivo | Namespace | Estado |
|---|---|---|
| `Assets/Scripts/Core/PersistentSingleton.cs` | `DarkFantasyGD.Core` | Completo. Singleton genérico con `DontDestroyOnLoad`. |
| `Assets/Scripts/Core/GameManager.cs` | `DarkFantasyGD.Core` | Completo como base. Carga de escenas y salida. `campSceneName = "Camp"`. |
| `Assets/Scripts/Inventory/PlayerInventory.cs` | `DarkFantasyGD.Inventory` | Completo como base. 5 slots, `TryAdd`/`TryRemove`/`Clear`, evento `OnInventoryChanged`. |
| `Assets/Scripts/Editor/DevSetup.cs` | `DarkFantasyGD.EditorTools` | Ejecutado el 2026-11-18 14:45. Generó `Boot.unity`, `DefaultPlayerMovement.asset` y regeneró `TestLighting.unity`. |

### Vertical Slice 1 — movimiento y dash (rama `feat/player-movement-dash`)

| Archivo | Namespace | Estado |
|---|---|---|
| `Assets/Scripts/Player/PlayerMovementData.cs` | `DarkFantasyGD.Player` | ScriptableObject con `moveSpeed`, `acceleration`, `deceleration`, `dashSpeed`, `dashDuration`, `dashCooldown`. |
| `Assets/Scripts/Player/PlayerInputReader.cs` | `DarkFantasyGD.Player` | Input System: `Move` (WASD/Flechas) y `Dash` (Space/LeftShift). Expone `MoveInput` y `OnDashPressed`. |
| `Assets/Scripts/Player/PlayerState.cs` | `DarkFantasyGD.Player` | Clase base de estado (C# puro). |
| `Assets/Scripts/Player/PlayerStateMachine.cs` | `DarkFantasyGD.Player` | Máquina de estados finitos (C# puro). |
| `Assets/Scripts/Player/PlayerIdleState.cs` | `DarkFantasyGD.Player` | Frenado suave y transición a `Move`. |
| `Assets/Scripts/Player/PlayerMoveState.cs` | `DarkFantasyGD.Player` | Movimiento 8-direccional normalizado con aceleración. |
| `Assets/Scripts/Player/PlayerDashState.cs` | `DarkFantasyGD.Player` | Impulso direccional, invulnerabilidad y retorno a `Move`/`Idle`. |
| `Assets/Scripts/Player/PlayerController.cs` | `DarkFantasyGD.Player` | Integra `Rigidbody2D`, datos, input, estados y sorting dinámico. |

- `Assets/Data/Player/DefaultPlayerMovement.asset` — **existe** (creado por `DevSetup`) con `moveSpeed` 5, `acceleration` 40, `deceleration` 50, `dashSpeed` 14, `dashDuration` 0.15 y `dashCooldown` 0.6.
- Los `.meta` de `Assets/Scripts/Player/*.cs` ya fueron generados por Unity.
- Validación local: `dotnet build` sobre `Assembly-CSharp-Editor.csproj` → **0 errores, 0 advertencias** (incluyendo temporalmente los scripts nuevos en el `.csproj` generado, que luego se restauró).
- QC aplicado: desuscripción de `InputAction`, `DefaultExecutionOrder(-100)`, bloqueo de giro durante el dash, guardado/confirmación de escenas en `DevSetup`, creación de carpetas de escenas, validación de `SaveScene`, `Interpolate` + colisión `Continuous` y `Boot` en el índice 0 del build.

### Escenas

- `Assets/Scenes/Levels/TestLighting.unity` — existe y fue regenerada por `DevSetup` el 2026-11-18 14:45.
  - Contiene: `Main Camera` (ortográfica, size 6, fondo azul oscuro), `Player_Placeholder`, `Global Light 2D` (azulada, intensidad 1) y `Warm Light` (punto naranja, radio 3).
  - `Player_Placeholder` tiene `Rigidbody2D` (gravity 0, interpolación, colisión continua, FreezeRotation), `CapsuleCollider2D` en los pies (`size 0.6 x 0.15`, `offset y -0.425`), `PlayerInputReader` y `PlayerController` con `DefaultPlayerMovement.asset` asignado.
- `Assets/Scenes/Boot/Boot.unity` — **existe** (6100 bytes), con `GameManager` e `Inventory`.
- `Assets/Scenes/SampleScene.unity` — escena de la plantilla original de Unity.
- `ProjectSettings/EditorBuildSettings.asset` — **`Boot.unity` está en el índice 0** y `SampleScene.unity` después.

### Assets

- `Assets/Art/Characters/TestCharacter.png` — placeholder de 231 bytes (prácticamente vacío).
- `Assets/Data/Player/DefaultPlayerMovement.asset` — asset de movimiento por defecto.
- Resto de `Art/`, `Audio/`, `Prefabs/`, `Scripts/` (salvo los scripts base y `Player/`) y `ThirdParty/`: vacías.

## Incidencia resuelta — jugador invisible (2026-11-18)

- **Síntoma:** en `TestLighting.unity` no se dibujaba nada y parecía que WASD no respondía.
- **Causa:** `Assets/Art/Characters/TestCharacter.png.meta` estaba truncado (100 líneas sin salto final), Unity lo rechazó como YAML inválido e ignoró el asset. `DevSetup` generó el `SpriteRenderer` con `m_Sprite: {fileID: 0}`, así que el jugador existía y se movía pero no se renderizaba.
- **Arreglo en `DevSetup.cs`:**
  - `EnsureCharacterSprite()` detecta que el PNG no carga como `Sprite`, borra el `.meta` corrupto, lo hace reimportar por Unity y reaplica los ajustes de importación (Sprite, PPU 32, Point).
  - Nuevo menú `DarkFantasyGD/Dev Setup/Repair Player Sprite`: repara el asset y reasigna el sprite (y material si falta) en el `PlayerController` de la escena abierta, guardándola.
  - `Create Test & Boot Scenes` ahora **aborta con error** si el sprite no se puede cargar, en lugar de generar un jugador invisible.
- **Validación:** `dotnet build Assembly-CSharp-Editor.csproj` → 0 errores, 0 advertencias.
- **Pendiente:** ejecutar `Repair Player Sprite` desde Unity (requiere editor) y confirmar visualmente el personaje.

## Pendientes conocidos

1. **Probar en Play** la rebanada de movimiento/dash: WASD y flechas, diagonales, aceleración/frenado, dash en 8 direcciones, invulnerabilidad, cooldown, orden de dibujado y ausencia de jitter/atravesamiento.
2. ~~**Commit** de la rebanada en `feat/player-movement-dash`~~ — **Resuelto** (ver commits de la sesión 2026-12-03).
3. **Revisión humana y merge a `main`**: el humano debe probar en Unity y explicar cada script.
4. **Crear contenido real de dark fantasy**: no hay GDD, arte, audio, datos ni narrativa en este proyecto (la documentación de `C:\Tere20\godot` pertenece a otro juego).
5. **Gameplay restante**: siguen vacíos diálogos, moralidad, campamento y UI. ~~Combate~~ — **Resuelto parcialmente** (ataque, parry, enemigo de prueba y vida implementados el 2026-12-03). Las carpetas `Camp`, `Morality`, `Utils` siguen vacías.
6. **Boot flow**: `GameManager` referencia la escena `"Camp"`, que aún no existe.

## Decisiones / notas

- No se editan `.unity`, `.prefab`, `.asset` ni `.meta` a mano (ver `.ai/AGENTS.md`).
- `Assembly-CSharp.csproj`, `Assembly-CSharp-Editor.csproj` y `DarkFantasyGD.slnx` son generados por Unity y están ignorados por Git.
- `dotnet` disponible en la máquina (10.0.401); `dotnet build` puede usarse para validar compilación.

---

## Cierre de sesión 2026-12-03

Rama: `feat/player-movement-dash`.

### Hecho en esta sesión (commits)

- `2731e93` fix: dirección del dash en el mismo frame y collider de pies.
- `da08b65` feat: ataque base del jugador con dummy de práctica.
- `b0c651c` feat: parry direccional con ventana de contraataque.
- `fcc0b2c` feat: enemigo de prueba con aviso (telegraph), ataque 360 y parry.
- `0d04dbd` feat: vida, knockback, invulnerabilidad, muerte y reinicio de la escena de prueba.

### Escena de prueba única

- `Assets/Scenes/Levels/TestLighting.unity` (en Build Settings) con: March (movimiento, dash, ataque, parry, vida), `Training_Dummy` (sin vida), `Training_Attacker` (enemigo de prueba con vida) y `Test_Restarter`.
- Menús de preparación idempotentes: `DarkFantasyGD/Dev Setup/Setup Enemy Test` y luego `Setup Health Test`.
- Checks: `DarkFantasyGD/Checks/{Attack, Parry, Parry (Play Mode), Enemy, Enemy (Play Mode), Health, Health (Play Mode)}`. Todos pasan en batchmode sin errores ni warnings.

### Valores ajustables (ScriptableObjects)

- `Assets/Data/Player/DefaultPlayerMovement.asset`: `moveSpeed`, `acceleration`, `deceleration`, `dashSpeed`, `dashDuration`, `dashCooldown`.
- `Assets/Data/Player/DefaultPlayerAttack.asset`: `damage`, `attackDuration`, `hitTime`, `attackCooldown`, `hitboxOffset`, `hitboxSize`, `hitMask`.
- `Assets/Data/Player/DefaultPlayerParry.asset`: `parryWindow`, `parryRecovery`, `parryCooldown`, `frontalHalfAngle`, `counterWindowDuration`, `counterDamageMultiplier`, `exposedDuration`.
- `Assets/Data/Player/DefaultPlayerHealth.asset` y `Assets/Data/Combat/DefaultTrainingAttackerHealth.asset`: `maxHealth`, `invulnerabilityDuration`, `knockbackSpeed`, `knockbackDuration`.
- `Assets/Data/Combat/DefaultTrainingAttacker.asset`: `moveSpeed`, `detectRange`, `attackRange`, `strikeReachBonus`, `attackHalfAngle`, `telegraphDuration`, `damage`, `attackCooldown`, `stunOnParry`.

### Placeholder (a sustituir)

- Barra de vida en mundo sin Canvas (`HealthBarPlaceholder`).
- Mensaje de muerte/reinicio por `OnGUI` y tecla R fija (`TestSceneRestarter`).
- Feedback por tintes de color (`PlayerFeedbackTint`, `TrainingAttacker`, `TrainingDummy`).
- Sprite `TestCharacter.png` y `Player_Placeholder`.
- Bindings de input fijos en código (`PlayerInputReader`).
- Reinicio = recarga completa de escena.

### Pendientes (sin hacer)

- Interfaz final de vida.
- Arte, animaciones y VFX/SFX de golpe, parry y muerte.
- Bindings a `.inputactions` con gamepad.
- Guardia de pausa para el dash (`timeScale` 0).
- Sorting por Transparency Sort Axis.
- `GameManager` referencia la escena `"Camp"`, que no existe.
- Confirmar el sprite del jugador con `Repair Player Sprite`.
- Decidir si se conservan `com.unity.ai.assistant` y `com.unity.ai.inference`.
- `PlayerMovementData` sin Tooltips.
- 3 archivos de `ProjectSettings` con solo cambios de fin de línea sin commitear (`com.unity.learn.iet-framework/Settings.json`, `ProjectAuditorSettings.asset`, `QualitySettings.asset`).
- No hay remoto configurado.
- Merge a `main` bloqueado hasta que el humano pruebe en Unity y apruebe (AGENTS.md §5).
- Inventario, moralidad, guardado e interfaz final siguen fuera de alcance.

## Moralidad en combate — Tarea 1 (2026-12-05, sin commitear)

### Qué existe

- **Núcleo (`Assets/Scripts/Morality/`)**: `MoralityMeter` (lógica pura, −100..+100, 5 niveles), `MoralityData`, `MoralStyleProfile`/`MoralStyleData` (un perfil de estilo por nivel), `PlayerMorality`, `WeightyMercySlowMotion` (cámara lenta 1 s sin pausa en enemigos con peso) y `MoralityDebugPanel` (solo depuración, OnGUI).
- **Combate**: tras un parry perfecto el enemigo queda aturdido (`IMercyTarget`). Rematar = mantener ATAQUE (`executeHoldTime`, tiempo no escalado); perdonar = PARRY cerca del aturdido (empujón, fase `Spared`). Sin decisión, el enemigo se recupera y la moral no cambia. `Health.Kill` y `Health.ApplyDirectDamage` nuevos.
- **Estilo por nivel (no potencia)**: multiplicadores de daño infligido y recibido, forma del dash (duración, embestida e invulnerabilidad extra) y Resplandor (poder, autodaño; el nivel 3 lo modula manteniendo el botón). `moveSpeed`, aceleración y velocidad del dash no cambian.
- **Datos (ScriptableObject)**: `Assets/Data/Morality/{DefaultMorality,DefaultMoralStyle}.asset`, `Assets/Data/Player/{DefaultPlayerMercy,DefaultPlayerRadiance}.asset`, `Assets/Data/Combat/WeightyTrainingAttacker.asset`.
- **Placeholders**: `MercyPromptPlaceholder` (avisos OnGUI sobre el enemigo con peso), `RadianceBurstPlaceholder` (anillo), tintes del Resplandor y del autodaño.

### Cómo probarlo

1. Menús en este orden: `Dev Setup/Setup Enemy Test`, `Setup Health Test`, `Setup Morality Test` (idempotente).
2. Controles: mantener ATAQUE sobre un aturdido para rematar; PARRY cerca del aturdido para perdonar; Q / L / botón central del ratón para el Resplandor (nivel 3: mantener = más fuerte); panel de depuración, teclas 1 a 5 fijan la moral (−80, −40, 0, 40, 80), 6 nueva incursión, 7 enemigo común/con peso, 8 reinicia el enemigo.
3. Checks: `DarkFantasyGD/Checks/Morality` y `Morality (Play Mode)`.

### Pendientes

- Incursión real (hoy `BeginRaid` solo se llama desde el panel).
- Guardado de la moral.
- Interfaz final (avisos, panel y feedback son placeholders OnGUI).
- Resplandor definitivo (hoy un pulso en área con anillo placeholder).
- Los valores de enemigos comunes (±1 con tope neto 5 por incursión) son una **propuesta**: en el GDD siguen PENDIENTES. Los de enemigos con peso (+8 / −15) salen de la tabla aprobada.
- La embestida del dash depende de que `radianceData` esté asignado (sonda en `PlayerRadianceData`).
- `WeightyMercySlowMotion` usa una lista manual de enemigos hasta que exista un registro de enemigos.

## Campamento — Tarea 2 (2026-12-05)

### Qué se hizo

- **Estado de sesión (sin guardado permanente)**: `Core/RunSession` (ScriptableObject con estado `[NonSerialized]`, reinicio por época en cada Play), `Core/CampLoopData`, `Core/ScrapCollector`, `Core/ScreenFadePlaceholder`, `Core/SceneExit`. `PlayerMorality` acepta una `session` opcional y la moral persiste entre escenas.
- **March tendido y arrastrado**: `PlayerDownedState` + `PlayerController.EnterDowned/IsDowned/RecoveredFromDowned` y `SetCarried/MoveCarried` (el rescate lo mueve desde fuera con el Rigidbody2D kinematic).
- **Kip** (`Companion/`): `KipData`, `KipCompanion` (Follow, Hide, Scavenge, React, Rescue). Nunca ataca ni es dañable. `Combat/ICombatThreat` (lo implementa `TrainingAttacker`) le dice cuándo hay combate.
- **Incursión** (`Raid/`): `ScrapPickup`, `RaidDirector`, `RaidDeathLoop` (muerte, arrastre, fundido, pérdida de chatarra, carga de Camp).
- **Campamento** (`Camp/`): `CampfireMood`/`CampfireMoodData`, `Campfire` (hoguera según la moral, chispas pálidas puntuales en el nivel 1), `CampArrival` (apertura y rescate).
- **Herramientas**: `Editor/DevSetupCamp.cs` (parte de `DevSetup`, ahora `partial`): menús `DarkFantasyGD/Setup Camp Scene` y `DarkFantasyGD/Setup Camp Loop (TestLighting)`, idempotentes. Sprites placeholder generados en `Assets/Art/Placeholders/` (cuadrado y círculo blancos; más limpio que tintar `TestCharacter`). Checks: `Editor/CampChecks.cs` (`RunCampChecks`, `RunCampPlaymodeChecks`) y `Editor/CampPlaymodeChecks.cs`.
- **Assets creados por DevSetup**: `Assets/Data/Session/RunSession.asset`, `Assets/Data/Camp/{DefaultCampLoop,DefaultCampfireMood}.asset`, `Assets/Data/Companion/DefaultKip.asset`, escena `Assets/Scenes/Levels/Camp.unity` (en Build Settings, al final).
- `TestSceneRestarter.reloadOnPlayerDeath` (por defecto true; false en TestLighting porque la muerte la gestiona `RaidDeathLoop`). `HealthPlaymodeChecks` lo restituye a true y apaga `RaidDeathLoop` para seguir probando el reinicio clásico.

### Cómo probarlo en Unity

1. Menús en este orden: `Setup Enemy Test`, `Setup Health Test`, `Setup Morality Test`, `Setup Camp Scene`, `Setup Camp Loop (TestLighting)`.
2. Abrir `Camp` y pulsar Play: March aparece tendido en el refugio con Kip al lado (imagen de apertura) y se levanta al cabo de unos segundos o al pulsar movimiento pasado el mínimo.
3. Teclas del panel de moral (1 a 5 = -80, -40, 0, 40, 80): la hoguera cambia de tamaño, color y luz (dorada y grande en 5; casi cenizas con chispas pálidas puntuales en 1).
4. Salir a la incursión por el marcador verde del borde derecho. En TestLighting: Kip se esconde cuando el enemigo se engancha, reacciona al rematar o perdonar y recoge las 4 chatarras; el contador aparece abajo a la izquierda.
5. Morir: Kip llega, arrastra a March hacia la izquierda, fundido a negro y vuelta a Camp con el mensaje "Kip te trajo de vuelta al refugio. Perdiste X de chatarra." La moral se conserva.
6. Salir vivo: marcador naranja del borde izquierdo de TestLighting; la chatarra pasa entera al campamento.
7. Checks: `DarkFantasyGD/Checks/Camp` y `Camp (Play Mode)`.

### Valores PROPUESTA o PENDIENTE en el GDD

- Fracción de chatarra perdida al morir (`deathLossFraction` = 0.5): PROPUESTA.
- Reacciones de Kip a rematar y perdonar (tintes, retroceso, temblor, acercamiento, multiplicador con peso): placeholder visual, PENDIENTES.
- Valores de la hoguera por nivel (escala, colores, luz, parpadeo, ambiente, chispas): derivados del GDD v1.7 pero sin cerrar; PENDIENTES de arte.
- Duraciones de despertar, arrastre y fundido: PROPUESTA.

### Deuda técnica

- No hay cámara que siga: Camp y TestLighting usan cámara fija de tamaño 6.
- La chatarra es un contador placeholder (no es inventario).
- El progreso de historia no existe aún, así que no hay nada que conservar salvo la moral.
- Con R o al morir el enemigo, TestLighting se recarga y las pickups reaparecen (el estado de recogida no se guarda).
- Ciclo conceptual de namespaces entre `Companion` y `Raid` (Kip conoce `ScrapPickup`; `RaidDeathLoop` conoce `KipCompanion`). No hay asmdefs, así que compila; conviene romperlo con una interfaz si se añaden asmdefs.
- Hook futuro del rescate (tardar más, dejarlo en el suelo según el estado): solo hay un comentario en `RaidDeathLoop`, sin implementar.
- Pendientes de Kip: "señala cosas" y "duerme lejos si March es despiadado".
- `CampLoopData` vive en `Core` (no en `Camp`) para que `Raid` no dependa de `Camp`.
- `RunSession` tiene un contador estático de época (único estado estático de gameplay permitido), justificado en el código.

## Acto I — Tarea 3 (2026-12-05)

Cubre el encargo 1 (apertura como Kip, llegada a Camp y primera visión de Tessa) y el encargo 2 (incursión con enemigo con peso, flashback y cierre). Todos los visuales son placeholder.

### Archivos

Core (encargo 1): `Act1Step`, `Act1WeightyOutcome`; `RunSession` ganó `Act1Step`, `FirstWeightyOutcome`, `RaidsBegun`, `PendingOpeningArrival`, `AdvanceAct1`, `RecordFirstWeightyOutcome` y el evento `Act1Changed`; `SceneExit` ganó `SetSceneOverride`/`ClearSceneOverride`/`CurrentTargetSceneName`.

Story (`Assets/Scripts/Story/`, namespace `DarkFantasyGD.Story`):
- Encargo 1: `Act1Data`, `Act1OpeningDirector`, `OpeningPhase`, `OpeningMarchFigure`, `KipPlayerController`, `FirstVision`, `VisionPhase`, `Act1CampRouter`.
- Encargo 2: `Act1RaidDirector`, `BeggingVisual`, `PaleMarks`, `FlashbackDirector`, `MalenAlly`, `Act1ClosingDirector`, `ClosingPhase`, `ClosingMalenAction`, `ClosingSubtitle`.
- Modificados por el encargo 2: `Act1Data` (campos nuevos, todos PROPUESTA, más `EndCardText`) y `Player/PlayerFeedbackTint` (solo cuatro getters de solo lectura: `ParryWindowColor`, `ParryRecoveryColor`, `DeflectFlashColor`, `DeflectFlashDuration`, para que Malen haga el mismo parry con los mismos colores).

Editor: `DevSetupAct1.cs`, `DevSetupAct1Story.cs`, `Act1Checks.cs`, `Act1PlaymodeChecks.cs`, `Act1StoryChecks.cs`, `Act1StoryPlaymodeChecks.cs`.

Datos/escenas generados por los setups: `Assets/Data/Story/{DefaultAct1,Act1CommonEnemyHealth,Act1WeightyEnemyHealth}.asset`; escenas `Act1_Opening`, `Act1_Raid`, `Act1_Flashback`, `Act1_Closing` en `Assets/Scenes/Levels/` (las tres últimas, al final de Build Settings sin mover índices). Nada se editó a mano.

### Menús de setup y checks

- `DarkFantasyGD/Setup Act1 Opening` (apertura, visión y enrutado de Camp) y `DarkFantasyGD/Setup Act1 Story` (Raid, Flashback y Closing). Idempotentes: la segunda ejecución da `0 cambio(s)`. Si falta la apertura, `Setup Act1 Story` la ejecuta antes.
- `DarkFantasyGD/Checks/Act1`, `Act1 (Play Mode)` (encargo 1) y `Act1 Story`, `Act1 Story (Play Mode)` (encargo 2). Por línea de comandos: `Act1Checks.RunAct1Checks`, `Act1Checks.RunAct1PlaymodeChecks`, `Act1StoryChecks.RunAct1StoryChecks`, `Act1StoryChecks.RunAct1StoryPlaymodeChecks`.
- Los checks de Play Mode del encargo 2 dirigen el combate por la API pública (`TryStartParry`, `StrikeNow`, `TryExecute`, `TrySpare`), como ya hacían los checks de combate: no dependen del foco de la ventana. El movimiento de March en el cierre usa un teclado virtual del Input System para comprobar con entrada real que el bloqueo funciona; `InputSettings` se guarda y se restaura.

### Cómo probar el recorrido completo en Unity

1. Menús: `Setup Enemy Test`, `Setup Health Test`, `Setup Morality Test`, `Setup Camp Scene`, `Setup Camp Loop (TestLighting)`, `Setup Act1 Opening`, `Setup Act1 Story`.
2. Abrir `Act1_Opening` y Play: Kip (WASD) llega a March, duda, lo agarra manteniendo E y lo arrastra al refugio (marcador del borde izquierdo).
3. Llegada a Camp (March tendido, sin pérdida). Quedarse tranquilo unos segundos: aparece la primera visión de Tessa (~4 s, input bloqueado).
4. Salir por el marcador verde del Camp: ahora lleva a `Act1_Raid` (mientras el acto no esté cerrado).
5. `Act1_Raid`: un enemigo común y, al derrotarlo, el enemigo con peso (marcas pálidas). Parry perfecto (K o botón derecho) justo cuando golpea: suplica de rodillas y 1 s de cámara lenta. Mantener ataque = rematar; parry cerca = perdonar. No hacer nada: se recupera y sigue. Tras decidir aparece la salida gris al borde derecho. Si March muere antes, Kip lo rescata y la salida de Camp vuelve a `Act1_Raid`.
6. `Act1_Flashback` (tinte cálido, sin Kip): tres enemigos comunes, Malen pelea y hace el parry con los mismos colores que el de March. La moral no cambia. Si March cae se recarga el flashback. Al vencer a todos: fundido y `Act1_Closing`.
7. `Act1_Closing`: caminar a la derecha; al acercarse a la persona arrodillada se bloquea el input, Malen hace lo contrario de lo elegido, aparece la línea, Malen se va, «Fin del Acto I», fundido y Camp (llegada normal, la salida vuelve a TestLighting).
8. Abrir `Act1_Closing` o `Act1_Flashback` directamente es válido: sin decisión previa el cierre usa `Act1Data.DebugDefaultOutcome`.

### Decisiones

Encargo 1:
- March de la apertura es un visual (`OpeningMarchFigure`), no un `PlayerController`.
- La duda de Kip ante March va en tres tramos (retroceso, pausa, reacercamiento) con el control bloqueado.
- El agarre exige mantener E (`PlayerInputReader` ganó Interact; se consulta, sin eventos).
- La visión marca `VisionSeen` al empezar y es elegible solo si `RaidsBegun == 0`.
- `SceneExit` tiene una salvaguarda: si el destino con override no está en Build Settings, carga el de `CampLoopData`.
- `RunSession` ganó `RaidsBegun` y `PendingOpeningArrival`; `CampPlaymodeChecks` cierra el acto al empezar para que la salida de Camp no vaya a `Act1_Raid` durante los checks antiguos.
- Disparadores neutros (sin texto) en lugar del anillo de cobre y de la palabra «hermano»: PENDIENTE del GDD.

Encargo 2:
- `Act1RaidDirector` hace `BeginRaid` y no se usa `RaidDirector`, porque este dibuja un contador de chatarra con OnGUI y el único texto permitido en el acto es la línea de Malen y el placeholder de fin. Tampoco hay `MercyPromptPlaceholder`. La salida al flashback es un `SceneExit` de destino Camp con override a `Act1_Flashback`: así reutiliza `EndRaidAlive` sin tocar `SceneExit`.
- La decisión se registra al escuchar `TrainingAttacker.MercyResolved` del enemigo con peso (remate o perdón explícito). Si el enemigo con peso muere por daño sin remate ni perdón, no hay decisión: el director lo restaura con `ResetForTest` y el encuentro sigue.
- Recarga con `WeightyDecided` o más: el enemigo con peso no aparece y la salida está activa desde el principio.
- Flashback: la moral no cambia porque la escena no tiene `PlayerMorality` (el campo es opcional en `PlayerController`: remate y perdón ocurren con delta 0). Es el mecanismo más limpio y no toca el código de combate. Consecuencia: en el flashback March usa el estilo moral neutro; sin Resplandor ni chatarra. Los checks lo verifican (delta 0 y moral de sesión intacta).
- Malen (flashback, PROPUESTA): marcas pálidas más leves (factor 0.35 sobre la opacidad del presente; 0 = ninguna). Sin colisión ni vida: los enemigos solo apuntan a March. Su parry usa el mismo `PlayerParryData` y los colores de `PlayerFeedbackTint` de March (ventana, destello del parry perfecto, recuperación).
- Muerte en el flashback: se recarga su propia escena (`gameObject.scene.name`); no se toca la sesión.
- Cierre: el bloqueo se hace desactivando el `PlayerInputReader` de March (sin cambios en Player). Se mantiene bloqueado hasta cargar Camp. El director llama a `MarkStarted` para que la llegada a Camp sea la normal aunque se abra la escena directa. La persona caída se representa con rotación de 90 grados y opacidad baja.
- El cierre usa el primer resultado con peso registrado; si es `None` usa `Act1Data.DebugDefaultOutcome` (Executed) sin escribirlo en la sesión.

### Valores PROPUESTA (en `Act1Data` salvo indicación)

- Encargo 1: velocidad de Kip, duda (distancia 2.8, retroceso, pausas), agarre (alcance 1.5, 0.8 s manteniendo E), colores y pulso del halo, tiempos de la visión (calma 8 s, quieto 3 s, 4 s de duración, fundidos) y todos sus colores.
- Incursión: aparición del enemigo con peso 1.5 s después del común; escala de rodillas 0.55; transición 0.25 s; opacidad de marcas 0.75; vida 40 (común) y 50 (con peso) en `Act1CommonEnemyHealth` y `Act1WeightyEnemyHealth`.
- Flashback: tinte (1, 0.82, 0.55), intensidad 1; retardo de reinicio 1.5 s y de victoria 1.2 s; Malen: velocidad 3, distancia de golpe 1.3, golpe de 8 cada 1.6 s, primer parry a los 2.5 s y luego cada 6 s, desvío al 60 % de la ventana, marcas al 35 %.
- Cierre: bloqueo a 3.5 unidades de la persona; pausas 1 s y 0.8 s; gesto de Malen 0.6 s; caída 0.8 s; velocidades de salida 2 y 2.2; línea 4 s; «Fin del Acto I» 3 s; resultado de depuración Executed.
- Maquetación de las tres escenas (posiciones, colores del suelo, bordes): provisional.

### Deuda técnica

- Todos los visuales, textos y colores son placeholder; la reacción de Kip a rematar y perdonar sigue PENDIENTE del GDD.
- No hay cámara que siga: las escenas del Acto I usan cámara fija de tamaño 6.
- `Act1RaidDirector` usa `TrainingAttacker.ResetForTest` (nombre de pruebas) para recuperar al enemigo con peso que muere por daño. Convendría un `Revive` público.
- `WeightyMercySlowMotion.targets` y las listas de enemigos de `MalenAlly` y `FlashbackDirector` son manuales hasta que exista un registro de enemigos.
- El estado del Acto I solo vive en memoria (sin guardado). Abrir una escena del acto a mano en una sesión nueva depende de los valores por defecto (`DebugDefaultOutcome`).
- Si el fotograma del editor tarda más de unos 100 ms, el destello del parry de Malen puede coincidir con el inicio del parry y el check de color de arranque fallaría de forma intermitente.
- Malen tiene movimiento por transform (sin física) y no esquiva obstáculos.
- Ciclo conceptual de namespaces entre `Story`, `Companion` y `Raid` (no hay asmdefs).

## Tarea 4 - Pulido del Acto I (2026-12-05)

### Hecho

- Cámara: `CameraFollow2D` + `CameraFollowData` (`Assets/Scripts/CameraRig/`), añadida y cableada en Camp y las cuatro escenas del Acto I por `DevSetup.EnsureCameraFollow` (límites por objeto o rectángulo en Camp).
- Kip señala: nuevo estado `KipState.Point`, campos `pointTargets` en `KipCompanion` y parámetros `Point*` en `KipData` (distancia de disparo, distancia de parada, distancia mínima a peligros, velocidad, tiempo de gesto, cooldown, saltito, inclinación, tinte). Evento `KipCompanion.PointedAt(Transform)`.
  - Prioridad: Rescue > React > Hide > Point > Scavenge > Follow. Point va por encima de Scavenge para que Kip avise de la chatarra antes de recogerla; el cooldown por objetivo (20 s) evita el bucle.
  - Si March está a menos de `pointTriggerDistance` (6) de un objetivo activo y sin cooldown, Kip va a `pointStandDistance` (1.4), se detiene `pointHoldTime` (1.4 s) con un gesto placeholder (tinte, saltito, inclinación hacia el objetivo; sin UI ni texto) y vuelve a Follow. Se abandona si March se aleja más de 1.5 x el disparo o el objetivo deja de estar disponible.
  - Objetivos peligrosos (cualquier `ICombatThreat`, p. ej. el enemigo con peso): Kip se planta sobre el segmento March-enemigo, a no más de `hideDistance` de March y sin bajar de `pointDangerDistance` (4) del enemigo. Nunca ataca.
  - Los objetivos inactivos u ocultos (enemigo con peso y salida hasta decidir) se ignoran; sin Find.
- Revivir propio: `TrainingAttacker.ProtectFromUnresolvedDeath` y `ReviveAfterUnresolvedDeath` sustituyen a `ResetForTest` en `Act1RaidDirector` (cierra la deuda anterior).
- Aviso mínimo: `MercyHint` (en `Raid_Act1Director`), línea tenue sin caja cuando el enemigo con peso está vulnerable, limitada a `Act1Data.MercyHintMaxShows` veces; valores `mercyHint*` en `Act1Data`.
- Herramientas: menú `DarkFantasyGD/Setup Act1 Polish` (cámara en las 5 escenas + `pointTargets` de Kip y `MercyHint` en Act1_Raid), idempotente; `SetupRaidScene` también llama a `EnsureRaidPolish`. Checks nuevos en `Act1StoryChecks` (pointTargets y MercyHint) y `CameraFollowChecks`.
- Camp: no se añadieron `pointTargets` (no hay objetivos de interés claros; Kip allí no tiene chatarra).

### Valores editables (PROPUESTA)

Todo en `KipData` (Point*), `CameraFollowData` y `Act1Data` (mercyHint*), con Tooltip y Min.

### Verificación

- `dotnet build Assembly-CSharp-Editor.csproj`: 0 errores (solo avisos CS0649 de campos serializados). csproj restaurados.
- Unity batchmode (proyecto cerrado): `SetupAct1Polish` 29 cambios la primera vez y 0 la segunda (idempotente). Checks estáticos con 0 fallos: CameraFollowChecks, Act1StoryChecks (incluye los nuevos), Act1Checks, CampChecks, MoralityChecks.
- Los checks de Play Mode sí corren en batchmode (sin `-quit`; corregido tras el reporte tester #1, T-002); los Act1/Story ya no dependen de `ResetForTest` del atacante.

### Pendiente de prueba humana

- Ver en Play Mode: el gesto de Kip (se nota o es excesivo), que señale chatarra, salida y enemigo con peso a buena distancia y sin estorbar, y que el cooldown no resulte pesado.
- Sensación de la cámara (suavizado, límites) en las cinco escenas.
- Aviso de piedad: legibilidad, tiempo en pantalla y número de veces.
- Revivir del enemigo con peso al morir por daño sin decisión.
- Reacción final de Kip a rematar/perdonar sigue PENDIENTE del GDD.

## Ajuste: escena inicial de Play (2026-12-05)

- `Assets/Scripts/Editor/PlayModeStartScene.cs`: `[InitializeOnLoad]` que fija `EditorSceneManager.playModeStartScene` a `Assets/Scenes/Levels/Act1_Opening.unity`, de modo que Play arranca ahí aunque no haya escena abierta (al salir vuelve la escena abierta). Menú conmutable `DarkFantasyGD/Play desde Act1_Opening` (EditorPrefs `DarkFantasyGD.PlayFromAct1Opening`, activo por defecto). Si la escena no existe avisa una vez con `Debug.LogWarning`.

## Reporte tester #1 — Acto I (2026-12-05)

- **Commit probado:** 40e103a (limpio salvo `?? .claude/skills/tester/`, sin seguimiento)
- **Unity:** cerrado (sin proceso `Unity.exe` y sin `Temp/UnityLockfile`). **Se pudo correr:** compilación, los 9 checks estáticos y los 7 de Play Mode en batchmode. **No se pudo correr:** nada quedó sin ejecutar, pero 5 de los 7 checks de Play Mode no llegan a probar nada por T-001.
- **Árbol git antes / después:** igual (`?? .claude/skills/tester/`); el único cambio posterior es este reporte añadido a `.ai/PROGRESS.md`.
- Logs en `C:\Users\aramv\AppData\Local\Temp\claude\a1157ec5267aedb4\0db77a24-6ebd-4f1b-8035-cfe3a77d0c15\scratchpad` (`build.log`, `<Clase>_<Metodo>.log` para los estáticos, `t1_<Clase>_<Metodo>.log` para los de Play Mode).

### Qué probé

| Prueba | Cómo | Resultado |
|---|---|---|
| Compilación | `dotnet build Assembly-CSharp-Editor.csproj` | PASS (0 errores; 116 avisos, todos CS0649) |
| .cs fuera de csproj | `git ls-files` contra los csproj | Ninguno del juego (`Welcome2DScript.cs` está en `Unity.2D.Welcome.csproj`) |
| Act1Checks | batchmode | PASS (66 PASS, Fallos: 0) |
| Act1StoryChecks | batchmode | PASS (58 PASS, Fallos: 0) |
| CameraFollowChecks | batchmode | PASS (25 PASS, Fallos: 0) |
| CampChecks | batchmode | PASS (50 PASS, Fallos: 0) |
| CombatChecks Attack / Parry / Enemy / Health | batchmode | PASS (10 / 11 / 17 / 16 PASS, Fallos: 0) |
| MoralityChecks | batchmode | PASS (40 PASS, Fallos: 0) |
| Act1 (Play Mode) | batchmode sin `-quit`, salida 0 | PASS (67 PASS, Fallos: 0) |
| Act1 Story (Play Mode) | batchmode sin `-quit`, salida 0 | PASS (129 PASS, Fallos: 0) |
| Camp (Play Mode) | batchmode sin `-quit`, salida 1 | FAIL (1 PASS, 1 FAIL): ver T-001 |
| Parry / Enemy / Health (Play Mode) | batchmode sin `-quit`, salida 1 | FAIL (1 PASS, 1 FAIL cada uno): ver T-001 |
| Morality (Play Mode) | batchmode sin `-quit`, salida 1 | FAIL (1 PASS, 1 FAIL): ver T-001 |
| Consola | grep en todos los logs de prueba y en `Logs/Editor-prev.log` | Sin `error CS`, `NullReference`, `[SceneExit] Faltan...` ni `Missing` del proyecto. `Logs/Editor-prev.log` solo trae trazas de excepción del paquete `AiEditorToolsSdk` de Unity (no son del proyecto) |
| Escenas del Acto I | lectura de los `.unity` (referencias a `{fileID: 0}` y componentes) | OK: ver abajo |
| Build Settings / datos | `EditorBuildSettings.asset`, `DefaultAct1.asset`, `DefaultCampLoop.asset` | OK |
| Flujo Kip → Camp → incursión → flashback → cierre | trazado por código | Cadena completa |

**Escenas (lectura estática).**
- Act1_Raid: ninguna referencia nula en componentes del proyecto. Kip tiene 5 `pointTargets`, `MercyHint` está en `Raid_Act1Director`, y `Raid_WeightyEnemy` y `Raid_FlashbackExit` se guardan inactivos (`m_IsActive: 0`), como espera `Act1RaidDirector.Start`. `Raid_FlashbackExit` tiene `loopData`, `playerBody` (Rigidbody2D `&401279056`), `session` y `fade`, y su `destination: 0` (Camp) con override es intencional según PROGRESS.
- Referencias `{fileID: 0}` encontradas, todas opcionales y comprobadas con `!= null` en el código:
  - `CameraFollow2D.companionTarget` (Act1_Opening) y `boundsRoot` (Camp, que usa el rectángulo de reserva).
  - `PlayerController.radianceData`/`morality` (Flashback) y `mercyData`/`radianceData`/`morality` (Closing).
  - `MoralityDebugPanel` en Camp y `BeggingVisual.attacker` en Closing.
- Build Settings contiene las 6 escenas del acto más Boot y SampleScene. Camp (índice 3) va antes de Act1_Opening (índice 4) y los GUID coinciden con los `.meta`.
- `PlayModeStartScene.ScenePath` = `Assets/Scenes/Levels/Act1_Opening.unity`, que existe.
- `DefaultAct1` = Act1_Opening, Act1_Raid, Act1_Flashback y Act1_Closing; `DefaultCampLoop` = Camp y TestLighting. Todas están en Build Settings.

**Flujo, por código.**
1. Apertura: `Act1OpeningDirector.DeliverRoutine` llama a `EndRaidAlive`, `AdvanceAct1(OpeningDone)` y `MarkPendingOpeningArrival`, hace el fundido y carga `loopData.CampSceneName`.
2. Visión: `FirstVision` llama a `AdvanceAct1(VisionSeen)`, solo si `Act1Step < VisionSeen && RaidsBegun == 0`.
3. Salida del campamento: `Act1CampRouter.Apply` hace `SetSceneOverride(Act1_Raid)` mientras el paso no sea `Closed`; después hace `ClearSceneOverride`, y `SceneExit` (destination Raid) lleva a TestLighting.
4. Incursión: en `Act1RaidDirector.Start` se llama a `BeginRaid` y a `SetSceneOverride(Act1_Flashback)`, y la salida y el enemigo con peso quedan ocultos.
   - Al morir o ser perdonado el común se programa la aparición del enemigo con peso.
   - `MercyResolved` llama a `RecordFirstWeightyOutcome` y `AdvanceAct1(WeightyDecided)` y activa la salida.
   - Si muere sin decisión, se revive (`ReviveAfterUnresolvedDeath`).
   - Si se recarga con el paso en `>= WeightyDecided`, la salida aparece directamente.
5. Flashback: `FlashbackDirector.VictoryRoutine` llama a `AdvanceAct1(FlashbackDone)` y carga Act1_Closing (o Camp si no se puede cargar). Si March muere, se recarga su propia escena.
6. Cierre: `Act1ClosingDirector` llama a `AdvanceAct1(Closed)` y carga Camp, y el router deja de redirigir.

La cadena `NotStarted → OpeningDone → VisionSeen → WeightyDecided → FlashbackDone → Closed` no tiene pasos sin avance. `AdvanceAct1` solo impide retroceder; los saltos se permiten.

### Hallazgos

#### T-001 - `PlayModeStartScene` hace fallar 5 de los 7 checks de Play Mode (arrancan en Act1_Opening en lugar de en su escena)
- **Qué pasó (evidencia):**
  - En `t1_CampChecks_RunCampPlaymodeChecks.log`, línea 393: `Opening scene 'Assets/Scenes/Levels/Camp.unity'`. Línea 583: `Entering Playmode with Reload Domain disabled.` Línea 585: `Loaded scene 'Assets/Scenes/Levels/Act1_Opening.unity'`. Después: `[CampChecks] FAIL Camp cargado: sesión, datos, March, Kip, hoguera y llegada presentes` y `[CampChecks] Fallos (camp playmode): 1`.
  - En `t1_CombatChecks_RunParryPlaymodeChecks.log` el check abre `TestLighting.unity` (línea 393) y Play carga `Act1_Opening.unity` (línea 585). Luego: `[CombatChecks] FAIL jugador y atacante presentes en Play Mode`.
  - Mismo patrón en Enemy (`FAIL jugador y enemigo presentes en Play Mode`), Health (`FAIL jugador, enemigo, vidas y restarter presentes`) y Morality (`FAIL jugador, enemigo, moralidad y cámara lenta presentes`).
  - Antes del commit c99f8b4 (15:20), los logs `v11_*Playmode*.log` de las 14:09–14:21 en el mismo scratchpad daban Fallos: 0 en los 7. En `v11_RunCampPlaymodeChecks.log` no hay carga de Act1_Opening al entrar en Play.
  - Causa, leída en el código:
    - `PlayModeStartScene.cs:31`: `EditorPrefs.GetBool(PrefKey, true)` (activo por defecto).
    - `PlayModeStartScene.cs:70`: `EditorSceneManager.playModeStartScene = scene;`.
    - Los checks abren su escena con `EditorSceneManager.OpenScene(...)` (por ejemplo `CampPlaymodeChecks.cs:60` y `ParryPlaymodeChecks.cs:44`) y luego llaman a `EditorApplication.EnterPlaymode()` (`CampPlaymodeChecks.cs:93`). Su `Sequence()` busca objetos en `SceneManager.GetActiveScene()` sin cargar antes su escena (`CampPlaymodeChecks.cs:343`, `ParryPlaymodeChecks.cs:206`), y Act1_Opening no tiene PlayerController, TrainingAttacker ni Campfire.
  - Act1 (Play Mode) pasa porque su escena es justo Act1_Opening. Act1 Story (Play Mode) pasa porque su primer caso carga Act1_Raid con `SceneManager.LoadScene` (`Act1StoryPlaymodeChecks.cs:450`).
- **Pasos para reproducir:**
  1. Con `DarkFantasyGD/Play desde Act1_Opening` activo (valor por defecto) y Unity cerrado, ejecutar `Unity.exe -batchmode -projectPath C:/Users/aramv/DarkFantasyGD -executeMethod DarkFantasyGD.EditorTools.CampChecks.RunCampPlaymodeChecks -logFile <log>`.
  2. Ver en el log `Loaded scene '.../Act1_Opening.unity'` tras `Entering Playmode`, el FAIL de "Camp cargado" y el código de salida 1.
  3. Lo mismo con `CombatChecks.RunParryPlaymodeChecks`, `RunEnemyPlaymodeChecks`, `RunHealthPlaymodeChecks` y `MoralityChecks.RunMoralityPlaymodeChecks`.
- **Esperado vs obtenido:** se esperaba que cada check entrara en Play en la escena que abre (Camp o TestLighting) y pasara como en v11. Se obtiene que Play arranca en Act1_Opening, el primer check de presencia falla, la secuencia se corta con `yield break` y no se prueba nada más (Camp, combate, vida y moral quedan sin regresión en Play Mode).
- **Severidad:** Alta (la suite automática de Play Mode no hace lo que dice; el juego en sí no se ve afectado).
- **Tipo:** Bloqueo (impide parte de la prueba).
- **Archivo o escena sospechosa:** `Assets/Scripts/Editor/PlayModeStartScene.cs:70`, junto con los `Begin()` y `Sequence()` de `CampPlaymodeChecks`, `ParryPlaymodeChecks`, `EnemyPlaymodeChecks`, `HealthPlaymodeChecks` y `MoralityPlaymodeChecks`. Desde el menú, con el editor abierto, por código ocurre lo mismo (misma llamada a `EnterPlaymode` con la preferencia por defecto), pero no lo verifiqué en interactivo.

#### T-002 - PROGRESS dice que los checks de Play Mode no corren en batchmode, pero sí corren
- **Qué pasó (evidencia):** `.ai/PROGRESS.md` (Tarea 4, Verificación) dice: "Los checks de Play Mode no se ejecutan en batchmode". Hoy `Act1Checks.RunAct1PlaymodeChecks` y `Act1StoryChecks.RunAct1StoryPlaymodeChecks` terminaron solos en batchmode sin `-quit`, con código 0 y `Fallos (... playmode): 0`. Los otros 5 terminaron con código 1 por T-001, no por el batchmode.
- **Pasos para reproducir:** ejecutar cualquier `Run...PlaymodeChecks` en batchmode sin `-quit`, como en T-001.
- **Esperado vs obtenido:** se esperaba que la nota coincidiera con el comportamiento real; obtenido: la nota es inexacta y puede llevar a no correr la suite de Play Mode.
- **Severidad:** Baja.
- **Tipo:** Pulido (documentación).

### No verificado / requiere prueba humana
- Checks de Play Mode Camp, Parry, Enemy, Health y Morality en HEAD. Motivo: T-001 los corta en el primer check. Habría que repetirlos con `DarkFantasyGD/Play desde Act1_Opening` desmarcado (no cambié la preferencia).
- Comportamiento desde el menú con el editor abierto: no se ejecutó en interactivo.
- Solo se ven jugando:
  - sensación de la cámara que sigue (suavizado, límites) en las cinco escenas;
  - legibilidad y tiempo en pantalla del aviso de piedad;
  - si el gesto de Kip al señalar se nota y no estorba, y el cooldown;
  - peso del parry perfecto y del revivir del enemigo con peso;
  - ritmo de la visión de Tessa, del flashback y del cierre;
  - claridad visual de las marcas pálidas y de Malen.
- Visión de Tessa: si el jugador sale de Camp antes de que salte, `FirstVision` ya no aparece (`RaidsBegun == 0`) y el acto pasa de `OpeningDone` a `WeightyDecided`. Por código es intencional (`CaseNoVisionAfterRaid`), pero hay que confirmar en juego que no se salta sin querer.

### Sospechas
- `CampPlaymodeChecks.cs:29` y `Act1PlaymodeChecks.cs:32` fijan `RaidSceneName = "TestLighting"` como constante, en lugar de leer `CampLoopData.RaidSceneName`. Hoy coinciden (`DefaultCampLoop.asset`: `raidSceneName: TestLighting`) y en v11 `CampPlaymodeChecks` pasaba con TestLighting, así que no hay fallo observado. Si se cambia la escena de incursión en los datos, esas esperas (`CampPlaymodeChecks.cs:510`, `:669`) fallarían por tiempo. Para confirmarlo habría que cambiar el dato y repetir (fuera del alcance del tester).
- `PlayModeStartScene` también se aplica en batchmode y en cualquier entrada en Play de una herramienta. Otros flujos de editor que abran una escena y entren en Play se verían igual de afectados. Solo lo comprobé con los 7 checks.

### Resumen
2 hallazgos (1 de bloqueo de la prueba, 1 de pulido); el peor es Alta (T-001: `PlayModeStartScene` deja sin efecto 5 de los 7 checks de Play Mode). Compilación, 9/9 estáticos y Act1 y Act1 Story de Play Mode pasan. Quedan sin probar Camp, Parry, Enemy, Health y Morality en Play Mode, y todo lo que es sensación de juego.

### Arreglo T-001 / T-002 (2026-12-05)

- `PlayModeStartScene.EnterPlaymodeInOpenScene()`: entra en Play en la escena abierta, ignorando `Act1_Opening` mientras dura el check (flag en `SessionState`, sobrevive a la recarga de dominio) y restaura la escena de arranque al volver a modo edición. Los 7 `*PlaymodeChecks` la usan en lugar de `EditorApplication.EnterPlaymode()`. El Play normal del usuario sigue arrancando en `Act1_Opening`.
- Verificación: `dotnet build` 0 errores; en batchmode los 7 checks de Play Mode (Camp, Parry, Enemy, Health, Morality, Act1, Act1 Story) salen con código 0 y `Fallos: 0`, y solo Act1 (cuya escena es Act1_Opening) carga Act1_Opening.
- T-002: corregida la nota de la Tarea 4 y la skill tester; los checks de Play Mode sí corren en batchmode sin `-quit`.

## Acto II — Tarea 6 (2026-12-05, sin commitear)

### Qué se hizo
- **Runtime** (`Core` y `Story`): `Act2Step` y `RunSession.AdvanceAct2/Act2Changed`; `Act2Data`, `Act2RaidZoneData`, `Act2EntryGuard`, `Act2CampRouter`, `Act2RaidDirector` (N comunes + enemigo con peso), `Act2MalenDirector` (+ `Act2MalenPhase`) y `Act2RevelationDirector` (+ `Act2RevelationPhase`). No se tocó nada del Acto I (ni `Act1CampRouter`, moral, Kip o campamento).
- **Editor**: `DevSetupAct2` (menú `DarkFantasyGD/Setup Act2`, idempotente) crea los assets y las escenas Act2_Grieta, Act2_Malen, Act2_Monasterio y Act2_Revelation, las añade a Build Settings tras las del Acto I y añade `Act2CampRouter` a Camp.
- **Checks**: `Act2Checks` (estático, `Checks/Act2`) y `Act2PlaymodeChecks` (`Checks/Act2 (Play Mode)`: perdonar en la Grieta, rematar en el Monasterio, revivir sin decisión, Malen con compuerta y reinicio por muerte, revelación en dos tiempos y router de Camp). Malen y la revelación aceleran tiempos con una copia en memoria de `Act2Data`.
- **Checks existentes ajustados** (cambio de comportamiento intencionado: tras cerrar el Acto I la salida de Camp va a Act2_Grieta): `Act1PlaymodeChecks.CaseExitRouting`, `CampPlaymodeChecks` (cierran también el Acto II en `Sequence` y `ResetSession`) y `Act1StoryPlaymodeChecks` (cierre).

### Flujo de escenas
Camp -> Act2_Grieta (incursión; decide `GrietaDecided`) -> Act2_Malen (se juega como Malen; `MalenSceneDone`) -> Camp -> Act2_Monasterio (incursión; `MonasteryDecided`) -> Act2_Revelation (corrección del recuerdo `MemoryCorrected`, visión nítida de Tessa, «Fin del Acto II», `Closed`) -> Camp (la salida vuelve a la escena de `CampLoopData`). No hay Acto III.

### Valores editables
- `Assets/Data/Story/DefaultAct2.asset` (Act2Data): nombres de escena, depuración `assumeAct1ClosedOnDirectOpen`, tinte/luz/tiempos de la escena de Malen, línea de Malen, líneas de corrección, distancias y luces de la revelación y de la visión, marcas de Tessa, cartel.
- `Assets/Data/Story/Act2GrietaZone.asset` y `Act2MonasteryZone.asset` (Act2RaidZoneData): escena de salida, paso que completan, retardo de aparición, nombre del enemigo con peso y luz de zona. Vida del enemigo con peso: `Act2WeightyEnemyHealth.asset`.

### Decisiones / desviaciones
- El cartel «Fin del Acto II» se muestra antes del fundido final (el fundido OnGUI taparía el texto); `Closed` se avanza al acabar el cartel.
- El tinte de Malen se serializa en su SpriteRenderer porque `PlayerFeedbackTint` captura el color base en Awake.

### Pendiente
- Ejecutar `DarkFantasyGD/Setup Act2` en Unity (y repetirlo: debe dar 0 cambios), luego `Checks/Act2`, `Checks/Act2 (Play Mode)` y los checks de Acto I/Camp ajustados.
- Probar a mano la sensación de la escena de Malen (compuerta, herido, línea), la revelación y la visión de Tessa.

## Tarea 7 — Acto III (2026-12-05, sin commitear)

### Qué se hizo
- **Runtime** (`Core` y `Story`): `Act3Step`, `KipTruthChoice`, `KipFinalReaction`, `Act3MalenOutcome` y en `RunSession` `AdvanceAct3/Act3Changed`, `RecordKipTruthChoice`, `RecordKipReaction`, `RecordMalenOutcome`; `Act3Data` (escenas, tablas de reacción de Kip por nivel moral, escena de Tessa, Bóveda, duelo con Malen, finales banda x desenlace), `Act3Rules`, `Act3CampRouter`, `Act3EntryGuard`, directores de las cuatro escenas, `Act3KipActor` y `Act3MalenBoss`. `TrainingAttacker` gana hooks aditivos (`MercyLocked`, `Guarding`, `HitIncoming`, `TelegraphMultiplier`, `TryBeginTelegraphNow`, `MovementOverride`) sin cambiar el comportamiento por defecto.
- **Editor**: `DevSetupAct3` (menú `DarkFantasyGD/Setup Act3`, idempotente) crea assets y escenas y las añade a Build Settings.
- **Checks nuevos**: `Act3Checks` (estático, `Checks/Act3`: assets, reglas puras, referencias no nulas de cada director, Camp y Build Settings) y `Act3PlaymodeChecks` (`Checks/Act3 (Play Mode)`: router, último fuego contando con niveles 1/2/3/5 y callando, Tessa, Bóveda con incursión, decisiones +8/-15, descubrimiento de Kip, duelo con piedad bloqueada, fase final, parry y cámara lenta, desenlaces, revivir sin decisión, recarga de la Bóveda y seis combinaciones de epílogo más el cierre). Los directores usan una copia en memoria de `Act3Data` con tiempos cortos.
- **Checks existentes ajustados** (cambio intencionado: con el Acto II cerrado la salida de Camp va a Act3_LastFire hasta cerrar el Acto III): `Act1PlaymodeChecks.CaseExitRouting`, `CampPlaymodeChecks` (cierran también el Acto III) y `Act2PlaymodeChecks.CaseCampRouter` (nuevo caso: Act2 Closed + Act3 sin empezar -> LastFire).

### Flujo de escenas
Camp -> Act3_LastFire (contar a Kip o callar; `KipDecided`; la salida del cráter lleva directa a Tessa) -> Act3_Tessa (tres días; `TessaSceneDone`) -> Act3_Boveda (incursión, dos enemigos con peso decididos: `VaultWeightyDecided`; arena; si Kip no sabe la verdad, descubrimiento; duelo con Malen; `MalenDecided`) -> Act3_Epilogue (final según banda moral x desenlace x reacción de Kip; `Closed`) -> Camp (la salida vuelve a la escena de `CampLoopData`).

### Pendiente de prueba humana
- Sensación y tiempos del duelo con Malen (combo, embestida, guardia, fase final lenta, ventana del parry y cámara lenta).
- Legibilidad de Malen en la fase final (tinte, aviso lento) y de los avisos de rematar/perdonar.
- Tiempos de las escenas (líneas, descubrimiento, fundidos) y ritmo del epílogo.
- `RaidDeathLoop` en la Bóveda puede esperar su tope de 10 s si Kip ya se fue (Leaves/Avenges): morir tras la marcha de Kip tarda más en volver a Camp.
- Los valores marcados PROPUESTA en `Act3Data` (tablas de reacción, finales, textos) no están cerrados en el GDD.

### Ajuste de runtime durante la verificación
- `Act3CampRouter.Apply`: con `Act3Step.Closed` ahora llama a `exit.ClearSceneOverride()` (antes no hacía nada y, con Camp ya cargado, el override anterior quedaba puesto). En el juego real no se notaba porque Camp se recarga al volver del epílogo.

## Tarea 8 — Encargo A (guardado e inventario) (2026-12-05, sin commitear)

### Qué se hizo
- **Inventario** (`DarkFantasyGD.Inventory`): `ScrapType` (id estable, nombre, color), `ScrapCatalog` (tipos + tipo por defecto, `Find(id)`), `ScrapStack` y `ScrapInventory` (Add, TryRemove, Count, Total, Entries de solo lectura, Clear, MoveAllTo y `LoseFraction`, que pierde exactamente `min(total, CeilToInt(total*fraccion))` repartido proporcionalmente entre tipos y con el resto de uno en uno a los tipos con más cantidad). Assets en `Assets/Data/Inventory`: `ScrapCatalog`, `ScrapIron` (por defecto), `ScrapCopper`, `ScrapGear`. `ScrapPickup` gana `scrapType` opcional (null = tipo por defecto).
- **RunSession**: bolsa de incursión y alijo son dos `ScrapInventory`; `RaidScrap`/`CampStash`/`ScrapChanged(int,int)`/`AddRaidScrap(int)` se mantienen (totales). Nuevos: `AddRaidScrap(string,int)`, `RaidScrapEntries`/`CampStashEntries`/`RaidScrapOf`/`CampStashOf`, `WeightyExecuted`/`WeightySpared` + `RecordWeightyDecision(bool spared)` (lo llama `PlayerMorality` con `EnemyWeight.Weighty`), `CaptureSnapshot`/`ApplySnapshot`, `LoadOutcome`, `ReloadFromDiskForTest`, campos serializados `catalog` y `saveConfig`.
- **Guardado** (`DarkFantasyGD.Save`, `Assets/Scripts/Save`): `SaveData`, `SaveConfig` (`Assets/Data/Save/SaveConfig.asset`), `SaveLoadOutcome`, `SaveService` estático (JsonUtility, escritura atómica `.tmp` + `File.Replace`/`Move`, validación, cuarentena de corruptos a `<archivo>.corrupt`, nunca lanza). Archivo: `Application.persistentDataPath/darkfantasy_save.json`.
- **Carga y autoguardado**: `Sync()` carga de disco al primer acceso de cada Play (época nueva) tras `ResetState`; `ApplySnapshot` fija `_epoch = s_epoch`, así que el siguiente `Sync` no lo borra. Cada cambio persistente (Advance*, Record*, StoreMorality, MarkStarted, BeginRaid, AddRaidScrap, EndRaidAlive/ByDeath) escribe a disco. No se registró hook `Application.quitting`: al escribir en cada cambio no hace falta y evitaría un estático con referencia a la sesión. Una incursión a medias al cargar pasa su chatarra al alijo y queda `raidActive=false`. `PendingRescue` y `PendingOpeningArrival` nunca se guardan.
- **Supresión**: `SaveService.IsSuppressed` es true sin config/desactivada, con `SessionState "DarkFantasyGD.PlayModeStartScene.Suspended"` (checks de Play Mode) y, en el editor, fuera de Play Mode. `SetTestOverride(ruta, suprimido)`/`ClearTestOverride()` redirigen para pruebas; los checks nunca tocan el guardado real.
- **Arranque**: `Act1OpeningDirector.Start` salta a Camp (sin reproducir ni marcar la llegada de apertura) si `LoadOutcome == Corrupt`, o `Loaded` con `Act1Step >= Act1Data.SkipOpeningFromStep` (campo nuevo, por defecto `OpeningDone`). En Corrupt llama a `MarkStarted` (estado limpio).
- **Editor**: `DevSetupSave` (`DarkFantasyGD/Setup Save & Inventory`, `DevSetup.SetupSaveAndInventory`, idempotente: 12 cambios la primera vez, 0 la segunda), menús `DarkFantasyGD/Save/Borrar guardado` y `Abrir carpeta del guardado`. Checks `SaveChecks` (`Checks/Save`) y `SavePlaymodeChecks` (`Checks/Save (Play Mode)`).

### Corrección T-001 (progreso supuesto)
- Los guardias de depuración (`Act2EntryGuard`, `Act3EntryGuard`) llaman a `RunSession.MarkProgressAssumed()` solo cuando de verdad suponen progreso (antes de avanzar los pasos). Mientras la marca esté puesta (`PersistenceDisabled`), `Persist()` no escribe a disco en todo ese Play. La marca se limpia en `ResetState` (nueva época de Play). Checks nuevos en `SaveChecks` (`progreso supuesto: ...`).

### Decisiones
- `SaveService` vive en `Save` aunque `RunSession` está en `Core`: no hay `asmdef`, todo es un solo ensamblado, así que la dependencia circular entre namespaces es inocua. `SaveService` valida los enums de Core con `Enum.IsDefined`.
- La moral se guarda como int sin clamp; si hiciera falta, `PlayerMorality`/`MoralityMeter.SetValue` ya la acota al leerla.

### Pendiente
- El HUD de chatarra por tipos (usa `ScrapType.Color`/`DisplayName`) es del encargo B.
- No hay UI de "continuar/nueva partida": borrar el guardado es solo por menú de editor.

## Tarea 8 — Encargo B (HUD) (2026-12-05, sin commitear)

### Qué se hizo
- **Runtime** (`DarkFantasyGD.UI`, `Assets/Scripts/UI`): `HudConfig` (ScriptableObject en `Assets/Data/UI/HudConfig.asset`: resolución de referencia y match del CanvasScaler, orden del Canvas, márgenes, barra de vida con colores y umbral de vida baja, nombres y colores de los 5 niveles morales, marcas, formatos de chatarra «Bolsa»/«Alijo», color/tamaño/posición del aviso de piedad y un flag de visibilidad por panel), `GameHud` (raíz del Canvas Overlay; aplica Canvas/CanvasScaler desde el config y vincula las vistas en `Start`), `HealthBarView` (fondo + relleno recortado por anclas, etiqueta «cur/max», color de vida baja; usa `Health.Changed`), `MoralityView` (solo nombre del nivel + 5 marcas, la actual con el color del nivel; usa `LevelChanged`; se oculta sin `PlayerMorality`), `ScrapView` (bolsa si hay incursión activa o contenido, alijo siempre, desglose por tipo con nombre y color del `ScrapType`; usa `ScrapChanged`), `MercyPromptView` (pinta el estado de los `MercyHint`) y `HudFont` (interna; fuente integrada `LegacyRuntime.ttf`, sin TMP). Sin EventSystem ni GraphicRaycaster; todos los gráficos con `raycastTarget` desactivado.
- **MercyHint**: se le quitó el `OnGUI` y expone `Visible`, `Alpha` y `Text` (además de `IsActive`/`CurrentAlpha`/`ShownCount`). La lógica de cuándo aparece y el límite `MercyHintMaxShows` no cambian. Texto, opacidad máxima y fundidos siguen en `Act1Data`; color, tamaño de fuente y posición vertical del aviso pasan a `HudConfig` (los campos `mercyHintColor/FontSize/ScreenY` de `Act1Data` quedan sin uso de render; se dejaron para no tocar el asset).
- **Editor**: `DevSetupHud` (`DarkFantasyGD/Setup HUD`, `DevSetup.SetupHud`, idempotente: 764 cambios la primera vez, 0 la segunda) crea `HudConfig` y el objeto `HUD` en 12 escenas. `HudChecks` (`Checks/HUD`) y `HudPlaymodeChecks` (`Checks/HUD (Play Mode)`).
- **Escenas con HUD**: Camp, Act1_Raid, Act1_Flashback, Act1_Closing, Act2_Grieta, Act2_Malen, Act2_Monasterio, Act2_Revelation, Act3_LastFire, Act3_Tessa, Act3_Boveda, Act3_Epilogue. Sin HUD: Act1_Opening (Kip) y TestLighting (escena de pruebas: conserva sus barras en el mundo, `MoralityDebugPanel`, `RaidDirector` con contador OnGUI, `MercyPromptPlaceholder` y `TestSceneRestarter`). Moral oculta donde no hay `PlayerMorality`; chatarra solo donde hay `ScrapCollector`; en Act3_Boveda el HUD escucha los 3 `MercyHint`.
- **Retirado**: `HealthBarPlaceholder` del jugador en las escenas con HUD (las de enemigos se quedan); `MoralityDebugPanel` de Camp. `DevSetupCamp` ya no lo añade, `DevSetupAct1Story.EnsureStoryMarch` ya no añade la barra del jugador y `CampChecks` exige que NO esté en Camp.
- **OnGUI en escenas jugables**: `HudChecks` verifica por reflexión que solo quedan `ClosingSubtitle`, `CampArrival`, `Act1OpeningDirector` (escena sin HUD), `Act3LastFireDirector` y `ScreenFadePlaceholder`.

### Decisiones
- Las vistas aplican posición, tamaño, colores y fuentes en runtime desde `HudConfig`, así que editar el asset surte efecto sin volver a ejecutar el setup; el setup solo crea la jerarquía y las referencias. En el editor (fuera de Play) los RectTransform de las vistas tienen el tamaño por defecto.
- `MercyHint` no se renombra ni se mueve: los checks existentes lo siguen encontrando.

### Pendiente de prueba humana
- Aspecto real del HUD en Game View (tamaños, colores, legibilidad sobre el fondo) y solape con el fundido/textos narrativos.
- Decidir si TestLighting debe tener HUD o quedarse como banco de pruebas.

## Tarea 9 — El Veredicto, núcleo (2026-12-06, sin commitear)

### Qué se hizo
- **Controles nuevos** (`PlayerInputReader`): mover WASD/flechas; dash Espacio (+LeftShift); atacar clic izquierdo (sin J); parry F y clic derecho (sin K); Resplandor V y clic central (sin Q ni L); interactuar E; **Q rematar y R perdonar** (acciones `VerdictExecute`/`VerdictSpare`, eventos `OnVerdictExecutePressed`/`OnVerdictSparePressed`), que solo hacen algo dentro del Veredicto. `TestSceneRestarter` ya no reinicia con R (la muerte sigue reiniciando sola con `restartDelay`).
- **Sin contraataque ni remate/perdón antiguos**: fuera la ventana de 0.6 s, el multiplicador x2, el salto de cooldown, `IsCounterWindowOpen`, el color de contraataque, rematar manteniendo ataque (`executeHoldTime`), perdonar con parry (`HandleParryPressed -> TrySpare`), `FindVulnerableTarget`/`mercyReach` y `PlayerExecuteState`/`executeDuration`.
- **Consciente vs bestia**: `TrainingAttackerData.conscious` (por defecto true; `SetConscious` para el editor). `TrainingAttacker.IsVulnerable` exige consciente; una bestia aturdida por parry no emite `VulnerabilityStarted` ni abre Veredicto. `DevSetupAct2` crea `Assets/Data/Combat/Act2BeastAttacker.asset` (copia del común con `conscious=false`) y se lo asigna a los comunes de Grieta/Monasterio y a la fauna de `Act2_Malen`. Conscientes: todo lo demás (Acto I, Bóveda, pesados, Malen).
- **Veredicto** (`PlayerController` + `PlayerVerdictState` + `IVerdictHost` + `VerdictOutcome`): el enemigo consciente que queda vulnerable tras un parry llama a `IVerdictHost.BeginVerdict` en la víctima de su golpe (March); también al reincorporarse por `ReviveAfterUnresolvedDeath`. March queda quieto (sin atacar/dash/parry), `Time.timeScale = verdictTimeScale` y `fixedDeltaTime` escalado (se guardan y restauran los originales; también en `OnDisable`/`OnDestroy`/muerte), el aturdimiento del enemigo no expira (`TrainingAttacker.StunHeld`) y la duración (1.2 s) y el bloqueo de entrada (0.15 s) se miden con `Time.unscaledTime`. Q/R durante el bloqueo se descartan (no se encolan). Sin decisión (Lapsed) o al interrumpirse (golpe de otro enemigo, muerte de March, objetivo muerto o desaparecido, caer tendido) el enemigo se recupera (`TrainingAttacker.RecoverFromStun`, emite `VulnerabilityEnded`) y no hay decisión ni delta moral. Eventos: `VerdictStarted(TrainingAttacker)`, `VerdictEnded(TrainingAttacker, VerdictOutcome)`; propiedades `IsInVerdict`, `VerdictTarget`, `IsVerdictInputLocked`. `TryExecute()`/`TrySpare()` se mantienen pero solo funcionan dentro de la ventana, pasado el bloqueo y sobre el objetivo del Veredicto. `MercyDecisionMade` y la moral no cambian.
- **`WeightyMercySlowMotion` eliminado** (y su creación en `DevSetup`, `DevSetupAct1Story`, `DevSetupAct2`, `DevSetupAct3`, que ahora retiran el objeto huérfano con `RemoveLegacySlowMotion`). `MoralityData` pierde `slowMotionDuration/TimeScale`.
- **Datos** (`PlayerMercyData`): `verdictDuration 1.2`, `verdictInputLock 0.15`, `verdictTimeScale 0.3`, `spareGuardDelay 0.3`, `spareDuration 0.2`, `executeScrapTypeId "scrap_iron"`, `executeScrapAmount 2`, `executeHealAmount 7.5` (~15% de los 50 de vida de March).
- **Recompensas**: rematar = control inmediato (sin estado de bloqueo), chatarra a la bolsa de la incursión (`RunSession` vía `PlayerMorality.Session`; sin sesión no se da) y cura (`Health.Heal`, con tope en el máximo, emite `Changed`). Perdonar = nada, y `TryStartParry` queda bloqueado `spareGuardDelay` segundos.
- **Colores**: carmesí (0.86, 0.08, 0.24) solo en el telegrafiado y la barra de progreso del enemigo (`lethalTelegraphColor`/`lethalProgressColor`) y en el destello del remate (`executeFlashColor`); fallo de parry de March en gris hierro (0.36, 0.37, 0.40) (`parryFailColor`); destellos de golpe recibido (March y enemigo) en blanco hueso (`hitFlashTint`). Los campos de color se **renombraron** a propósito: así las escenas ya guardadas con los rojos antiguos serializados toman los valores nuevos sin regenerar cada color.
- **Textos**: `mercyHintText` «Q — rematar   ·   R — perdonar»; `MercyPromptPlaceholder` con Q/R; «(R para reiniciar ya)» eliminado.

### Checks
- Estáticos: `MoralityChecks.RunMoralityChecks` (datos del Veredicto, consciente por defecto, `VerdictOutcome`), `Act2Checks` (asset de bestia y fauna bestia), `Act1StoryChecks`/`Act2Checks`/`Act3Checks` (ya no hay objeto de cámara lenta).
- Play Mode: `MoralityPlaymodeChecks` (nuevos casos: datos y bindings, Veredicto sin decisión ~1.2 s, entrada real Q/R con teclado virtual y bloqueo de 0.15 s, recompensas, bestia, interrupciones) y adaptados `ParryPlaymodeChecks`, `EnemyPlaymodeChecks`, `Act1StoryPlaymodeChecks`, `Act2PlaymodeChecks`, `Act3PlaymodeChecks`, `CampPlaymodeChecks`, `HudPlaymodeChecks`.

### Decisiones
- Rematar no entra en un estado de bloqueo (`executeDuration` desaparece): la ventaja es inmediata; perdonar mantiene el empujón de `spareDuration` y además bloquea el parry.
- Un golpe que interrumpe el Veredicto también hace que el enemigo se recupere en el acto.
- La barra de vida roja de los enemigos (`HealthBarPlaceholder`) no se tocó.

### Pendiente
- Regenerar escenas/assets con los DevSetup (ver lista en el informe) y probar en Unity.
- Kip y la viñeta del Veredicto (otro encargo) se cuelgan de `VerdictStarted`/`VerdictEnded`.

### Kip testigo y viñeta del Veredicto (Tarea 9, encargo C)
- **Kip testigo** (`KipCompanion`, datos en `KipData`, sección "Testigo del Veredicto"): sustituye la reacción placeholder a rematar/perdonar (ya no hay estado `React`, retroceso ni temblor; `KipState.React` queda obsoleto). Escucha `VerdictStarted/VerdictEnded` de March: al abrirse alza una piedra placeholder (hijo `Stone` con el sprite circular, gris piedra); al cerrarse con `Spared`/`Lapsed`/`Interrupted` la baja; con `Executed` además baja la cabeza (squash vertical del sprite y la piedra cae un poco) unos segundos y se yergue. Todo con `Time.unscaledDeltaTime`. `Reacted` se sigue disparando desde `MercyDecisionMade` (lo usan checks y escenas). Lectura para tests: `IsStoneRaised`, `IsHeadBowed`, `StoneProgress`, `BowAmount`, `Data`.
- Ajuste en `KipData`: `stoneColor`, `stoneScale`, `stoneRestOffset`, `stoneRaisedOffset`, `stoneMoveDuration`, `stoneBowDrop`, `bowSquash`, `bowDuration`, `bowTransition`. `KipCompanion.Awake` aplica color/escala/posición de la piedra desde `KipData`, así que se afina sin regenerar escenas. Se eliminaron de `KipData` los campos de la reacción antigua (`execute*`, `spare*`, `weightyMultiplier`, `reactSpeed`).
- **Viñeta del Veredicto** (`VerdictVignetteView`, hijo `VerdictVignette` del HUD, primer hijo para quedar bajo el resto): Image a pantalla completa, `raycastTarget=false`, con textura radial generada en código una vez (foco lunar transparente, bordes azul medianoche). Fundido de entrada/salida con tiempo sin escalar; con `Executed` deja un destello carmesí (0.86, 0.08, 0.24) que se desvanece; con `Spared` fundido normal. Ajuste en `HudConfig`, sección "Viñeta del Veredicto": colores, alfas, radio del foco (`verdictMoonInnerRadius`, `verdictMoonFalloff`: afectan a la textura al generarla), duraciones. `GameHud` gana `march` y `verdictView` (cableados por `DevSetupHud`). Lectura para tests: `CurrentAlpha`, `IsShowing`, `IsFlashing`, `CurrentColor`.
- **Regenerar con DevSetup** (para crear la piedra de Kip y el cableado del HUD): `SetupCampScene`, `SetupCampLoop`, `SetupAct1Story`, `SetupAct2`, `SetupAct3` y por último `SetupHud`. Los assets `KipData`/`HudConfig` existentes toman los nuevos campos por sus valores por defecto.
- **Checks**: `CampChecks.RunCampChecks` (piedra cableada y `KipData` válido en Camp y TestLighting), `HudChecks.RunHudChecks` (viñeta cableada y `HudConfig` válido), `CampPlaymodeChecks` (piedra alzada en el Veredicto real; baja al perdonar; cabeza gacha y recuperación al rematar) y `HudPlaymodeChecks` (viñeta y Kip con los eventos del Veredicto lanzados por reflexión).
- Cosmético: espacio en `* Controller.ExternalSpeedMultiplier` de `PlayerMoveState`.
