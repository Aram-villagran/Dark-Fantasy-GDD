# PROGRESS.md — Estado real del proyecto

> Última actualización: 2026-11-18
> Motor: Unity 6 (`6000.6.0f1`), URP 2D, C#

## Resumen

El proyecto es un **esqueleto técnico inicial**. No hay gameplay jugable todavía: existen la estructura de carpetas, cuatro scripts base, una escena de prueba de iluminación y una herramienta de editor que aún no se ha ejecutado.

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
├── Data/                (vacía)
├── Prefabs/             (vacía)
├── Scenes/
│   ├── Boot/            (vacía — falta Boot.unity)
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
| `Assets/Scripts/Editor/DevSetup.cs` | `DarkFantasyGD.EditorTools` | Herramienta de editor **no ejecutada todavía**. Ver pendientes. |

### Escenas

- `Assets/Scenes/Levels/TestLighting.unity` — existe.
  - Contiene: `Main Camera` (ortográfica, size 6, fondo azul oscuro), `Player_Placeholder` (sprite placeholder, escala 2x), `Global Light 2D` (azulada, intensidad 1) y `Warm Light` (punto naranja, radio 3).
  - Generada por `DevSetup.cs`.
- `Assets/Scenes/Boot/Boot.unity` — **no existe** (la carpeta `Boot/` está vacía).
- `Assets/Scenes/SampleScene.unity` — escena de la plantilla original de Unity.
- `ProjectSettings/EditorBuildSettings.asset` — solo registra `SampleScene.unity`; `Boot.unity` no está en Build Settings.

### Assets

- `Assets/Art/Characters/TestCharacter.png` — placeholder de 231 bytes (prácticamente vacío).
- Resto de `Art/`, `Audio/`, `Data/`, `Prefabs/`, `Scripts/` (salvo los 4 scripts) y `ThirdParty/`: vacías.

## Pendientes conocidos

1. **Ejecutar `DevSetup`** desde el menú `DarkFantasyGD > Dev Setup > Create Test & Boot Scenes` para generar/regenerar `TestLighting.unity`, crear `Boot.unity` e importar el sprite como pixel art (32 PPU, filtro Point).
2. **Crear contenido real de dark fantasy**: no hay GDD, arte, audio, datos ni narrativa en este proyecto (la documentación de `C:\Tere20\godot` pertenece a otro juego).
3. **Gameplay**: no hay movimiento, combate, diálogos, moralidad, campamento ni UI. Las carpetas `Camp`, `Combat`, `Morality`, `Utils` están vacías.
4. **Git**: el proyecto **no es un repositorio Git** todavía (no hay `.git`). Se agregó `.gitignore` para Unity 6, pero falta `git init`.
5. **Boot flow**: `GameManager` referencia la escena `"Camp"`, que aún no existe.

## Decisiones / notas

- No se editan `.unity`, `.prefab`, `.asset` ni `.meta` a mano (ver `.ai/AGENTS.md`).
- `Assembly-CSharp.csproj`, `Assembly-CSharp-Editor.csproj` y `DarkFantasyGD.slnx` son generados por Unity y están ignorados por Git.
- `dotnet` disponible en la máquina (10.0.401); `dotnet build` puede usarse para validar compilación.
