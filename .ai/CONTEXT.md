# CONTEXT.md — Estado maestro del proyecto

> Última actualización: 2026-11-18
> Rama activa: `feat/player-movement-dash`
> Base: `main` @ `eddfafe` (`chore: initial project baseline and .ai workflow`)
> Ruta del proyecto: `C:\Users\aramv\DarkFantasyGD`

Este documento es la fuente de verdad para retomar el trabajo. `AGENTS.md` define las reglas; `PROGRESS.md` el inventario; `CURRENT_TASK.md` la tarea en curso; `CONTEXT.md` (este archivo) la foto completa del proyecto.

---

## 1. Identidad del proyecto

| Campo | Valor |
|---|---|
| Nombre | DarkFantasyGD |
| Motor | Unity 6 (`6000.6.0f1`) |
| Pipeline | URP 2D |
| Lenguaje | C# |
| Input | Input System (nuevo) |
| Perspectiva | 2D Top-Down 3/4 (estilo Stardew Valley) |
| Game feel objetivo | Ágil, estilo Hades II |
| Género | Dark fantasy / acción-RPG |
| Estado | Vertical Slice 1 jugable en Unity (probada 2026-11-18), pendiente de merge a `main` |

---

## 2. Arquitectura

### 2.1 Capas

```
Datos            PlayerMovementData (ScriptableObject, Assets/Data/)
   │
Input            PlayerInputReader  →  MoveInput + event OnDashPressed
   │
Lógica           PlayerController  →  PlayerStateMachine
   │                                   ├── PlayerIdleState
   │                                   ├── PlayerMoveState
   │                                   └── PlayerDashState
   │
Física           Rigidbody2D (gravityScale 0, FreezeRotation, Interpolate, Continuous)
   │
Presentación     SpriteRenderer (sorting dinámico) + Light2D / URP 2D
   │
Herramientas     DevSetup (editor) → genera escenas, jugador y asset por defecto
```

### 2.2 Flujo por frame

1. `PlayerInputReader` (`[DefaultExecutionOrder(-100)]`) lee el teclado en `Update`.
2. `PlayerController.Update` actualiza `FacingDirection` (excepto en `DashState`) y delega en la FSM.
3. `PlayerController.FixedUpdate` delega en la FSM; solo ahí se aplica física con `Time.fixedDeltaTime`.
4. `PlayerDashState` fija la velocidad en `Enter()` y la mantiene hasta cumplir `dashDuration`.
5. `PlayerController.LateUpdate` ajusta `SpriteRenderer.sortingOrder = RoundToInt(-y * 100)`.

### 2.3 Núcleo existente

| Script | Namespace | Rol |
|---|---|---|
| `Assets/Scripts/Core/PersistentSingleton.cs` | `DarkFantasyGD.Core` | Singleton genérico con `DontDestroyOnLoad`. |
| `Assets/Scripts/Core/GameManager.cs` | `DarkFantasyGD.Core` | Carga de escenas y salida. Referencia `"Camp"`. |
| `Assets/Scripts/Inventory/PlayerInventory.cs` | `DarkFantasyGD.Inventory` | 5 slots, `TryAdd`/`TryRemove`/`Clear`, evento `OnInventoryChanged`. |
| `Assets/Scripts/Editor/DevSetup.cs` | `DarkFantasyGD.EditorTools` | Genera escenas, jugador y asset de movimiento desde un menú. |

### 2.4 Vertical Slice 1 — movimiento y dash

| Script | Rol |
|---|---|
| `PlayerMovementData.cs` | SO de solo lectura: `moveSpeed` 5, `acceleration` 40, `deceleration` 50, `dashSpeed` 14, `dashDuration` 0.15, `dashCooldown` 0.6. |
| `PlayerInputReader.cs` | Crea/activa/desactiva/libera `InputAction`; WASD + flechas, Space + LeftShift. |
| `PlayerState.cs` | Base de estado en C# puro (sin `MonoBehaviour`). |
| `PlayerStateMachine.cs` | `Initialize`, `ChangeState` con `Exit()` → `Enter()`, `HandleUpdate`, `HandleFixedUpdate`. |
| `PlayerIdleState.cs` | Frenado con `deceleration`; pasa a `Move` con input. |
| `PlayerMoveState.cs` | Movimiento 8-direccional normalizado; acelera hacia `input * moveSpeed`. |
| `PlayerDashState.cs` | Dirección por input o `FacingDirection`; invulnerable durante el dash; vuelve a `Move`/`Idle`. |
| `PlayerController.cs` | Integra `Rigidbody2D`, datos, input y FSM; expone `IsInvulnerable` y `FacingDirection`. |

### 2.5 Decisiones de diseño

- **Patrón State en C# puro:** los estados no heredan de `MonoBehaviour`; la FSM garantiza `Exit()` → `Enter()`.
- **Datos fuera de la lógica:** los parámetros viven en un `ScriptableObject` editable en el Inspector.
- **Input desacoplado:** `PlayerInputReader` no conoce al jugador; solo expone `MoveInput` y `OnDashPressed`.
- **Física solo en `FixedUpdate`:** el dash y el movimiento usan `fixedDeltaTime`.
- **Escenas reproducibles:** `DevSetup` genera el entorno; no se edita YAML a mano.
- **Sorting dinámico:** orden por `-y * 100` (deuda: migrar a Transparency Sort Axis en URP 2D).

---

## 3. Reglas de ingeniería (resumen operativo)

1. **No editar** `.unity`, `.prefab`, `.asset` ni `.meta` como texto/YAML.
   - Cambios de escena: scripts en `Assets/Scripts/Editor/` o instrucciones de Inspector.
2. **Datos en `ScriptableObject`** dentro de `Assets/Data/`.
3. **Referencias por `[SerializeField]`**; prohibido `GameObject.Find`, `FindObjectOfType` y similares.
4. **Eventos C#** (`Action` / `UnityEvent`) para comunicación entre sistemas.
5. **Namespaces obligatorios:** `DarkFantasyGD.<Modulo>` (ej. `DarkFantasyGD.Player`, `DarkFantasyGD.Combat`).
6. **Física 2D:** `Rigidbody2D` con `gravityScale = 0`, `FreezeRotation` y colliders solo en los pies.
7. **Validación:** `dotnet build` si hay `.csproj`; corregir errores y warnings introducidos.
8. **Documentación viva:** actualizar `PROGRESS.md`/`CURRENT_TASK.md` antes de cerrar una tarea.
9. **Merge a `main`:** solo cuando el humano pruebe en Unity y pueda explicar cada script.
10. **`QC_BUNDLE.txt`** es temporal y está ignorado por Git; nunca se commitea.

---

## 4. Roles multi-agente

| Rol | Responsabilidad | Entregable |
|---|---|---|
| **Orquestador / Tech Lead** | Define alcance, divide tareas, integra resultados y mantiene `CONTEXT.md`, `PROGRESS.md` y `CURRENT_TASK.md`. | Plan y estado actualizado. |
| **Arquitecto de Gameplay** | Contratos entre sistemas, FSM, datos, eventos y decisiones de diseño. | Diseño técnico y firmas de API. |
| **Ingeniero C# / Unity** | Implementa scripts de runtime respetando reglas y namespaces. | Código compilable. |
| **Ingeniero de Herramientas de Editor** | `DevSetup`, generación de escenas/assets, validaciones de editor. | Herramientas reproducibles. |
| **QA / QC** | Revisa fugas, física, acoplamiento, deuda técnica y compilación. | Hallazgos priorizados. |
| **Documentador** | GDD, arte, música, contexto y bundles de revisión. | Documentación lista para copiar. |
| **Revisor humano** | Prueba en Unity, explica los scripts y aprueba el merge. | Aprobación final; máxima autoridad. |

### Protocolo de handoff

1. El **Orquestador** actualiza `CURRENT_TASK.md` y asigna alcance.
2. El **Ingeniero** implementa en la rama activa, sin editar archivos serializados.
3. Se valida con `dotnet build` (0 errores / 0 warnings).
4. El **Documentador** regenera `.ai/QC_BUNDLE.txt`.
5. **QA/QC** revisa y devuelve hallazgos priorizados.
6. El **Ingeniero** corrige solo lo señalado.
7. El **Revisor humano** prueba en Unity y explica los scripts.
8. Solo entonces: commit en la rama y merge a `main`.

Reglas de convivencia:
- Un solo dueño por archivo a la vez.
- Nadie edita `Library/`, `Temp/`, `Logs/`, `UserSettings/` ni `.meta` a mano.
- Todo cambio de comportamiento debe quedar reflejado en `PROGRESS.md`.

---

## 5. Estado de la Rebanada 1

### Implementado

- 8 scripts en `Assets/Scripts/Player/`.
- `DevSetup.cs` extendido y endurecido tras QC:
  - guarda escenas modificadas antes de continuar;
  - confirma sobrescritura de escenas existentes;
  - crea `Assets/Scenes/Levels` y `Assets/Scenes/Boot`;
  - valida `SaveScene`;
  - configura `Rigidbody2D` con `Interpolate` y `Continuous`;
  - inserta `Boot` en el índice 0 del build.
- **Unity ya importó el proyecto y `DevSetup` ya se ejecutó** (2026-11-18 14:45):
  - generó los `.meta` de `Assets/Scripts/Player/`;
  - creó `Assets/Data/Player/DefaultPlayerMovement.asset`;
  - creó `Assets/Scenes/Boot/Boot.unity`;
  - regeneró `Assets/Scenes/Levels/TestLighting.unity`;
  - dejó `Boot` primera en Build Settings.

### Validado

- `dotnet build Assembly-CSharp-Editor.csproj` → **0 errores, 0 advertencias**.
- Scripts nuevos incluidos temporalmente en el `.csproj` generado y luego restaurado.
- `DevSetup.cs` normalizado a UTF-8 sin BOM (byte por byte idéntico, sin caracteres corruptos ni `U+FFFD`).
- Escena inspeccionada: `Player_Placeholder` tiene `Rigidbody2D` (gravity 0, interpolación, colisión continua, FreezeRotation), `CapsuleCollider2D` en pies (`0.6 x 0.15`, offset `y -0.425`), `PlayerInputReader` y `PlayerController` con el asset asignado.
- `DefaultPlayerMovement.asset` verificado con los valores 5 / 40 / 50 / 14 / 0.15 / 0.6.

### Pendiente (bloqueante para cerrar la rebanada)

1. **Probar en Play** (matriz mínima) — **HECHO 2026-11-18**: movimiento, dash y cooldown verificados por el humano.
   - WASD y flechas, incluidas diagonales normalizadas.
   - Aceleración/frenado suaves, sin jitter con cámara siguiendo.
   - Dash con Space y LeftShift en las 8 direcciones.
   - Dash sin input usa la última dirección mirada.
   - `IsInvulnerable` activo solo durante `dashDuration`.
   - Cooldown de 0.6 s respetado.
   - Sin atravesar colliders delgados a 14 u/s.
   - Orden de dibujado correcto al moverse en Y.
2. **Commit** en `feat/player-movement-dash` (aún no existe commit de la rebanada).
3. **Explicar cada script** y **merge a `main`** solo con aprobación humana.

### Deuda conocida (no bloqueante)

- Dash se dispara con `Time.timeScale = 0`; añadir guardia al implementar pausa.
- Bindings fijos en código; migrar a un asset `.inputactions` con gamepad y reasignación.
- `sortingOrder` por código; migrar a Transparency Sort Axis `(0, 1, 0)` en URP 2D.
- `GameManager` referencia la escena `"Camp"`, que aún no existe.
- `TestCharacter.png` es un placeholder de 231 bytes.

---

## 6. Estado de Git

```
Rama: feat/player-movement-dash
Base: main @ eddfafe
```

Cambios sin commitear:

```
 M .ai/AGENTS.md
 M .ai/PROGRESS.md
 M .gitignore
 M Assets/Scenes/Levels/TestLighting.unity
 M Assets/Scripts/Editor/DevSetup.cs
 M ProjectSettings/EditorBuildSettings.asset
?? .ai/CONTEXT.md
?? .ai/CURRENT_TASK.md
?? Assets/Data/
?? Assets/Scenes/Boot/
?? Assets/Scripts/Player.meta
?? Assets/Scripts/Player/
```

- `.ai/QC_BUNDLE.txt` está ignorado por Git (`.gitignore`, línea 73).
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `.vs/`, `.idea/`, `.csproj` y `.slnx` están ignorados.
- Los `.meta` de los scripts nuevos aparecerán como archivos nuevos después de abrir Unity.

---

## 7. Próximos pasos sugeridos (post-Rebanada 1)

1. Cámara con seguimiento suave (Cinemachine) y bounds del nivel.
2. Animator + blends direccionales usando `FacingDirection` y velocidad.
3. Golpe/combate cuerpo a cuerpo con hitboxes y daño.
4. Interacción con objetos y NPCs.
5. Escena `Camp` y flujo `Boot → Camp → Level`.
6. Migrar input a `.inputactions` con gamepad.
7. Configurar Transparency Sort Axis y pivotes de sprites.

---

## 8. Archivos de referencia

| Archivo | Uso |
|---|---|
| `.ai/AGENTS.md` | Reglas obligatorias de ingeniería. |
| `.ai/PROGRESS.md` | Inventario y estado real del proyecto. |
| `.ai/CURRENT_TASK.md` | Alcance y criterios de la tarea activa. |
| `.ai/CONTEXT.md` | Este documento maestro. |
| `.ai/QC_BUNDLE.txt` | Paquete temporal para revisión (ignorado por Git). |
