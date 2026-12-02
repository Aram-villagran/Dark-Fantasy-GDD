# AGENTS.md — Reglas del proyecto DarkFantasyGD

Estas reglas son obligatorias para cualquier agente (humano o IA) que trabaje en este repositorio.

## 1. Motor y stack

- **Motor:** Unity 6 (`6000.6.0f1`).
- **Pipeline de render:** URP 2D.
- **Lenguaje:** C#.
- **Input:** Input System (nuevo).
- No introducir dependencias, paquetes ni patrones de otros motores (Godot, Unreal, etc.).

## 2. Prohibido editar archivos serializados a mano

- **No editar directamente** archivos `.unity`, `.prefab`, `.asset` o `.meta` como texto/YAML.
- Los cambios de escena, prefab o assets se hacen de una de estas dos formas:
  1. Vía scripts de editor en `Assets/Scripts/Editor/`.
  2. Mediante instrucciones claras y reproducibles para el Inspector de Unity.
- Si un cambio requiere tocar YAML, primero se crea o extiende una herramienta en `Assets/Scripts/Editor/` que lo genere.

## 3. Arquitectura desacoplada

- **Comunicación por eventos:** usar eventos C# (`Action` / `event`) o `UnityEvent`. Evitar acoplamiento directo entre sistemas.
- **Datos en ScriptableObject:** todo dato de diseño (items, enemigos, stats, diálogos, configuraciones) vive en `ScriptableObject` dentro de `Assets/Data/`.
- **Referencias explícitas:** usar `[SerializeField]` para exponer referencias en el Inspector.
- **Prohibido `GameObject.Find`, `FindObjectOfType`, `FindObjectsOfType`** y búsquedas por nombre/tag en runtime, salvo justificación documentada en el código y en `.ai/PROGRESS.md`.
- Mantener los namespaces existentes (`DarkFantasyGD.Core`, `DarkFantasyGD.Inventory`, etc.).

## 4. Validación antes de terminar una tarea

Antes de dar una tarea por terminada:

1. Verificar que compila con `dotnet build` si existe al menos un `.csproj` en la raíz del proyecto.
2. Corregir cualquier error o warning introducido por el cambio.
3. Actualizar `.ai/PROGRESS.md` con lo hecho, lo pendiente y cualquier decisión relevante.

## 5. Regla de aprendizaje (merge a `main`)

- **Ningún cambio se fusiona a `main`** hasta que el humano:
  1. Lo pruebe en Unity, y
  2. Pueda explicar qué hace cada script involucrado.
- Mientras no se cumpla eso, el trabajo vive en una rama o queda sin mergear.

## 6. Convenciones rápidas

- Un archivo por clase, con el nombre de la clase.
- Scripts de runtime en `Assets/Scripts/<Sistema>/`; scripts de editor en `Assets/Scripts/Editor/`.
- Sin `Debug.Log` de depuración en código que vaya a `main` (usar logs solo en herramientas de editor o temporalmente en ramas).
- Comentarios y documentación en español, código e identificadores en inglés.

## 7. Perspectiva, física y código

- **Perspectiva:** 2D Top-Down 3/4 (estilo Stardew Valley), con game feel ágil (estilo Hades II).
- **Física 2D:** `Rigidbody2D` con `gravityScale = 0` y `freezeRotation = true` (constraint `RigidbodyConstraints2D.FreezeRotation`).
- **Colisionadores:** ubicados únicamente en los pies del personaje; el cuerpo visual no debe colisionar.
- **Namespaces obligatorios:** `DarkFantasyGD.<Modulo>` (por ejemplo `DarkFantasyGD.Player`, `DarkFantasyGD.Combat`). Cada módulo de gameplay usa su propio namespace; no usar `namespace DarkFantasyGD` a secas ni namespaces sueltos.
