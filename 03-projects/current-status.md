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
9. ~~Supresión real de ventanas en segundo plano en Windows (`SW_SHOWMINNOACTIVE`), diálogo al cerrar y registro de `TrayIcon` en bandeja del sistema.~~ (Completado — Releases `v0.4.0-alpha` y `v0.4.1-alpha` publicados)
10. ~~Icono propio multi-resolución `racinghub.ico` incrustado en el binario Win32 (`<ApplicationIcon>`), ventanas Avalonia, System Tray y refresco de identidad/caché en barra de tareas de Windows 11 (`SetCurrentProcessExplicitAppUserModelID` + `SHChangeNotify`) + **Lección 5**.~~ (Completado — Release `v0.4.2-alpha` publicado)
11. ~~Mejora de interfaz responsiva y ligera, reordenación de simuladores en la barra lateral arrastrando desde el asa de 3 líneas, inicio automático con Windows (con opción `--minimized` en bandeja sin renderizar ventana) y sonido breve al abrir todas las apps + **Lección 6**.~~ (Completado)
12. ~~Detección de instancia única con `Mutex` (`SingleInstanceGuard`) y aviso nativo `"RacingHUB ya está iniciado."` al intentar abrir una segunda instancia + **Lección 7**.~~ (Completado)
