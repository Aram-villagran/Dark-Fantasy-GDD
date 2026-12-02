# CURRENT_TASK.md — Vertical Slice 1

> Rama: `feat/player-movement-dash`
> Fecha: 2026-11-18
> Estado: implementado y **probado en Unity** (2026-11-18); pendiente explicar scripts y merge a `main`.

## Tarea

**Vertical Slice 1: Movimiento 8-direccional y Dash con Máquina de Estados**

## Objetivo

Dar al jugador control top-down 3/4 con game feel ágil: movimiento en 8 direcciones con aceleración/frenado y un dash direccional con invulnerabilidad temporal y cooldown.

## Alcance

1. Datos de movimiento configurables en un `ScriptableObject`.
2. Lectura de input con el Input System (`Move` en WASD/Flechas, `Dash` en Space/LeftShift).
3. Máquina de estados finitos en C# puro con estados `Idle`, `Move` y `Dash`.
4. `PlayerController` que integra `Rigidbody2D`, datos, input y estados.
5. Integración en `DevSetup` para que la escena de prueba genere al jugador completo.

## Archivos

### Nuevos

- `Assets/Scripts/Player/PlayerMovementData.cs`
- `Assets/Scripts/Player/PlayerInputReader.cs`
- `Assets/Scripts/Player/PlayerState.cs`
- `Assets/Scripts/Player/PlayerStateMachine.cs`
- `Assets/Scripts/Player/PlayerIdleState.cs`
- `Assets/Scripts/Player/PlayerMoveState.cs`
- `Assets/Scripts/Player/PlayerDashState.cs`
- `Assets/Scripts/Player/PlayerController.cs`
- `Assets/Data/Player/DefaultPlayerMovement.asset` (lo genera `DevSetup` al ejecutarse)

### Modificados

- `Assets/Scripts/Editor/DevSetup.cs`

## Criterios de aceptación

- [x] `PlayerMovementData` con `moveSpeed`, `acceleration`, `deceleration`, `dashSpeed`, `dashDuration` y `dashCooldown`.
- [x] Movimiento 8-direccional normalizado con aceleración y frenado en `FixedUpdate`.
- [x] Dash en la dirección del input o en la última dirección mirada, con invulnerabilidad durante `dashDuration`.
- [x] Cooldown de dash respetado (`dashCooldown`).
- [x] Regreso a `Move` o `Idle` al terminar el dash.
- [x] `PlayerController` expone `IsInvulnerable` y `FacingDirection`.
- [x] Orden de render dinámico en `LateUpdate` según `-transform.position.y * 100`.
- [x] `DevSetup` crea el asset por defecto y configura `Player_Placeholder` (Rigidbody2D, collider en pies, input y controller).
- [x] Compila sin errores en Unity.
- [x] El humano lo prueba en Unity (2026-11-18: movimiento, dash y cooldown verificados).
- [ ] El humano explica cada script y se hace el merge a `main`.

## Notas

- No se editaron `.unity`, `.prefab`, `.asset` ni `.meta` a mano; la escena se regenera/actualiza con `DevSetup`.
- Los `.meta` de los scripts nuevos los generará Unity al importar.

## QC aplicado (2026-11-18)

- [x] `PlayerInputReader`: se desuscribe `HandleDashPerformed` antes de `Dispose`.
- [x] `PlayerInputReader`: `[DefaultExecutionOrder(-100)]` para leer input antes que `PlayerController`.
- [x] `PlayerController`: `FacingDirection` no se actualiza durante `DashState`.
- [x] `DevSetup`: `SaveCurrentModifiedScenesIfUserWantsTo()` al inicio y aborta si el usuario cancela.
- [x] `DevSetup`: confirma sobrescritura con `EditorUtility.DisplayDialog` antes de regenerar cada escena.
- [x] `DevSetup`: crea `Assets/Scenes/Levels` y `Assets/Scenes/Boot` con `EnsureFolder` y valida el resultado de `SaveScene`.
- [x] `DevSetup`: `Rigidbody2D` con `Interpolate` y `CollisionDetectionMode2D.Continuous`.
- [x] `DevSetup`: `Boot` se inserta en el índice 0 de Build Settings.

### Deuda anotada (no corregida en esta iteración)

- El callback de dash se dispara con `Time.timeScale = 0`; añadir guardia cuando exista menú de pausa.
- Bindings fijos en código (WASD, flechas, Space, LeftShift): migrar a un asset `.inputactions` con soporte de gamepad y reasignación.
- `sortingOrder` por código: migrar a Transparency Sort Axis `(0, 1, 0)` en el Renderer 2D con sprites de pivote en pies.

## Punto de reanudación — sesión del 2026-11-18

- **Commit de la rebanada:** `7a9594a` (`feat(player): movimiento 8-direccional y dash con FSM`) en `feat/player-movement-dash`. `main` sigue en `eddfafe`, sin merge.
- **Probado en Unity:** movimiento 8-direccional, dash y cooldown. **No existe salto**; el desplazamiento vertical observado es el dash.
- **Merge bloqueado:** falta que el humano confirme que entiende cada script (regla de aprendizaje, `AGENTS.md` §5). Explicación resumida por script disponible en el historial de la sesión.
- **Repo remoto pendiente:** no hay remote y `gh` no está autenticado. Opciones: ejecutar `gh auth login` o crear el repo en la web y pasar la URL. Nombre propuesto: `dark-fantasy-game` (privado).
- **Siguiente tarea tras el merge:** crear `feat/combat-system` y ejecutar la Rebanada 2 (núcleo `DarkFantasyGD.Combat`, ataque del jugador, `DevSetup` + `TrainingDummy`, `dotnet build` y `.ai/QC_BUNDLE.txt`).
- **Pendiente de decidir:** `Packages/manifest.json` incluye `com.unity.ai.assistant` y `com.unity.ai.inference` añadidos por el editor; confirmar si se conservan.
