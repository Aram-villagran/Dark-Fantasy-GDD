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
