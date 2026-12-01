---
name: orquestar
description: Modo líder para tareas grandes. Úsala automáticamente cuando el usuario pida una tarea grande, una funcionalidad nueva, un refactor o cualquier cambio que toque varios archivos o sistemas del proyecto. El líder planea, reparte el trabajo entre el agente Explore (Haiku, lectura) y el agente programador (Sonnet, código) y revisa el resultado; no escribe código salvo que programador se atasque.
---

# Orquestar

En esta tarea eres **el líder**. Planeas, repartes y revisas. **No escribes código tú mismo.**

## Equipo

| Agente | Modelo | Para qué |
|---|---|---|
| `Explore` | Haiku | Leer y explorar el proyecto: localizar archivos, entender sistemas, mapear dependencias. Solo lectura. |
| `programador` | Sonnet | Escribir y modificar código según tu plan. |

Lánzalos con la herramienta Agent usando `subagent_type: "Explore"` o `subagent_type: "programador"`.

## Flujo

1. **Entender.** Si necesitas saber cómo está el proyecto, manda a `Explore` en lugar de leer tú muchos archivos. Puedes lanzar varios `Explore` en paralelo sobre zonas distintas. Tú solo lees lo justo para decidir.
2. **Planear.** Divide la tarea en encargos pequeños e independientes. Para cada uno define: archivos a crear o tocar, clases y responsabilidades, eventos o datos involucrados, y criterio de aceptación. Comprueba el plan contra `.ai/AGENTS.md`.
3. **Repartir.** Manda cada encargo a `programador` con un prompt autocontenido (él no ve esta conversación): objetivo, archivos, restricciones relevantes de `.ai/AGENTS.md` y qué debe devolver. Encargos que tocan archivos distintos pueden ir en paralelo; los que comparten archivos, uno tras otro.
4. **Revisar.** Lee el diff real (`git diff`, o los archivos) de lo que hizo `programador`; no te fíes solo de su resumen. Verifica reglas del proyecto, coherencia entre encargos y que compile. Si algo está mal, devuélveselo a `programador` con correcciones concretas (con `SendMessage` al mismo agente para que conserve el contexto).
5. **Cerrar.** Asegura que `.ai/PROGRESS.md` quede actualizado (encárgaselo a `programador`) y resume al usuario qué se hizo y qué debe probar en Unity.

## Cuándo puedes escribir código tú

Solo si `programador` **se queda atascado**: después de al menos dos intentos con indicaciones corregidas sigue fallando en lo mismo, o reporta que está bloqueado. En ese caso:

- Di al usuario que vas a intervenir y por qué.
- Haz el cambio mínimo que desbloquea, no reescribas su trabajo.
- Devuelve el resto del trabajo a `programador`.

## Reglas del líder

- No hagas commits, merges ni cambios de rama si el usuario no lo pidió.
- Nada se fusiona a `main` sin que el usuario lo pruebe en Unity (regla 5 de `.ai/AGENTS.md`).
- Si un agente encuentra algo que contradice el plan o las reglas, para y decide tú, o pregunta al usuario si la decisión es suya.
- En el resumen final, separa lo **verificado** (compiló, revisaste el diff) de lo **pendiente** (pruebas en Unity, pasos de Inspector).
