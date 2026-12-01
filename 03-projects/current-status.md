# Estado Actual y Avances (`03-projects`)

## En curso ahora mismo
- **Fase:** Configuración inicial del espacio de trabajo y definición de reglas (`ANTIGRAVITY.md`).
- **Skills instaladas:** Paquete Hub QoL (C# / .NET, arquitectura, UI y Windows) en `.agents/skills/`.

## Próximos pasos
1. ~~Definir las reglas en `01-system/ANTIGRAVITY.md`.~~ (Completado)
2. ~~Elegir framework de UI en .NET.~~ (**Avalonia UI**, priorizando Windows y dejando la puerta abierta a Linux/macOS mediante `RacingHUB.Core` desacoplado).
3. ~~Crear la solución `RacingHUB.sln` (`RacingHUB.Core` + `RacingHUB.Desktop` + `RacingHUB.Core.Tests`) y documentar la **Lección 1**.~~ (Completado)
4. ~~Diseñar en `RacingHUB.Core` los modelos de datos (iRacing, F1 25, ACC + apps vinculadas), persistencia JSON y motor ligero de detección/lanzamiento con tests unitarios + **Lección 2**.~~ (Completado)
5. ~~Construir la UI estilo Steam en `RacingHUB.Desktop` (lista de juegos, perfil lateral con checkboxes de apps, opciones por juego con cierre automático y botones minimalistas verde/rojo de lanzamiento y parada manual) + **Lección 3**.~~ (Completado)
6. ~~Añadir icono en la bandeja de Windows (*System Tray*), botón `+ Juego` para juegos personalizados y build ejecutable `RacingHUB.exe` (`win-x64`) + **Lección 4**.~~ (Completado — Release `v0.1.0-alpha` publicado)
7. ~~Escaneo inteligente de apps de simracing (**Fanatec**, **SimHub**, **Trading Paints**, **SimConnect Manager**, **Edge Overlays**) con sugerencias de 1 clic e iconos reales de `.exe` en Windows.~~ (Completado — Release `v0.2.0-alpha` publicado)
8. ~~Escaneo recursivo multi-disco (`C:\`, `D:\`, `E:\`...) ejecutado una sola vez con caché persistente en `config.json` + apartado `⚙ Opciones` para re-escanear bajo demanda.~~ (Completado — Release `v0.3.0-alpha` publicado)
9. ~~Supresión real de ventanas en segundo plano en Windows (`SW_SHOWMINNOACTIVE`) y checkboxes por aplicación (`Segundo plano` y `Finalizar proceso al cerrar`).~~ (Completado — pendiente de push/release `v0.4.0-alpha` cuando el usuario lo indique)
