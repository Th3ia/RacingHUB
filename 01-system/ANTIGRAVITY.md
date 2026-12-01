# ANTIGRAVITY.md — Reglas del Sistema

Este archivo define las reglas operativas que Antigravity debe seguir al trabajar en **RacingHUB**.

## 1. Estructura del Proyecto
- `01-system/` — Reglas y convenciones que Antigravity debe seguir (`ANTIGRAVITY.md`).
- `02-context/` — Contexto estable: visión del producto, público objetivo, guía de estilo, referencias técnicas.
- `03-projects/` — Estado actual, tareas activas y avances en curso (incluyendo la guía didáctica en `learning-dotnet/`).
- `04-outputs/` — Entregables terminados, demos de la interfaz y `CHANGELOG.md`.
- `99-archive/` — Material antiguo o descartado que pueda servir de referencia.

## 2. Stack Tecnológico
- **Lenguaje / Runtime:** C# / .NET 8+
- **UI Framework:** **Avalonia UI** (con foco principal en **Windows**; arquitectura desacoplada para facilitar compatibilidad futura con Linux/macOS).
- **Skills activas:** Consultar `.agents/skills/` para patrones de arquitectura, C#, UI y fiabilidad en Windows.

## 3. Reglas de Trabajo
1. **Uso obligatorio de skills al programar:** Siempre que haya que escribir o modificar código, se deben consultar y aplicar las skills necesarias de `.agents/skills/`.
2. **Control estricto de GitHub:** No hacer `git push` (ni publicar cambios en GitHub) hasta que el usuario lo indique explícitamente.
3. **Rendimiento por encima del diseño:** Priorizar siempre el rendimiento, el bajo consumo de CPU/RAM y la ausencia de bloqueos mientras el simulador está corriendo. El diseño visual se puede refinar después; una base lenta es más difícil de corregir.
4. **Enfoque didáctico en C# / .NET:** El usuario está aprendiendo C# y .NET. Cada avance técnico importante debe documentarse de forma clara y didáctica en `03-projects/learning-dotnet/` explicando el *porqué* de cada concepto, archivo y patrón utilizado.
5. **UI sencilla y separación de responsabilidades:** Mantener la interfaz simple y separar claramente la lógica de detección de procesos/lanzamiento de apps de la capa de UI.
6. **Trazabilidad del proyecto:**
   - Documentar avances y tareas activas en `03-projects/`.
   - Registrar entregables, demos y cambios relevantes en `04-outputs/CHANGELOG.md`.
   - Mover documentos o pruebas descartadas a `99-archive/` en lugar de eliminarlos si pueden servir de referencia.
