# Changelog (`04-outputs`)

Todos los entregables terminados, demos de interfaz y cambios relevantes de **RacingHUB** se registrarán aquí.

## [Unreleased]
- **Fix icono nativo de `RacingHUB.exe` y barra de tareas de Windows 11 (`<ApplicationIcon>` + `racinghub.ico`):** Creado icono propio multi-resolución (`16x16` a `256x256`) en `Assets/racinghub.ico`, incrustado como recurso Win32 PE (`RT_GROUP_ICON`) en `RacingHUB.Desktop.csproj`, unificado en `MainWindow`, `ClosePromptWindow` y `TrayIcon`, y añadido `SetCurrentProcessExplicitAppUserModelID` + `SHChangeNotify` en `Program.cs` para invalidar la caché del icono genérico en Windows Explorer (`avalonia-logo.ico` movido a `99-archive/`) + **Lección 5**.
- **Fix icono en System Tray (`App.axaml.cs`):** Registrado `_trayIcon` en la aplicación con `TrayIcon.SetIcons(this, [_trayIcon])` para que aparezca visible en la bandeja del sistema de Windows al minimizar o arrancar.
- **Elección al cerrar RacingHUB (`ClosePromptWindow` + `AppCloseBehavior`):** Al pulsar la `X`, puedes elegir entre *Minimizar a la bandeja* o *Cerrar del todo* (finalizar el proceso), con opción de *Recordar mi elección* y selector permanente en `⚙ Opciones`.
- **Supresión real de ventanas en segundo plano (Win32 `SW_SHOWMINNOACTIVE`):** Cuando una app tiene activado *Segundo plano*, RacingHUB la minimiza automáticamente sin robar foco al simulador aunque la app (SimHub, Fanatec, overlays) ignore el flag de inicio minimizado.
- **Control por aplicación (`Segundo plano` + `Finalizar proceso al cerrar`):** Cada app permite elegir si abrir en segundo plano o primer plano, y si finalizar el árbol de procesos (`Kill(entireProcessTree: true)`) para evitar que se quede minimizada en la bandeja o usar cierre normal de ventana. Suite ampliada a **11/11 tests**.
- **Escaneo recursivo multi-disco con caché persistente:** `LocalAppDiscoveryService` busca en todos los discos locales fijos (`C:\`, `D:\`, `E:\`, etc.) evitando carpetas del sistema (`Windows`, `steamapps`, `node_modules`, enlaces simbólicos), se ejecuta **solo en el primer arranque** y guarda las rutas en caché dentro de `config.json` (`0%` disco/CPU en arranques posteriores).
- **Apartado `⚙ Opciones`:** Nueva vista en la barra lateral con el estado de la caché y botón **"Re-escanear todos los discos"** bajo demanda.
- **Escaneo automático de apps de simracing (`LocalAppDiscoveryService`):** Al iniciar (o pulsando *Buscar en PC*), busca de forma rápida y acotada en `Program Files`, `Program Files (x86)` y `LocalAppData` tus apps conocidas (**Fanatec Control Panel / FanaLab**, **SimHub**, **Trading Paints**, **SimConnect Manager** y **Edge Overlays**) y las muestra como sugerencias de 1 clic.
- **Iconos nativos de Windows (`WindowsAppIconLoader`):** Extrae y cachea el icono real de cada `.exe` en Windows (con badge monograma de respaldo) tanto en las sugerencias como en las apps vinculadas. Suite ampliada a **9/9 tests**.
- **System Tray** añadido en `App.axaml.cs`: cerrar la ventana oculta la app en segundo plano sin detener el monitor; menú en bandeja con *Abrir RacingHUB*, *Cerrar apps lanzadas* y *Salir*.
- Soporte para añadir y eliminar juegos personalizados (`+ Juego` seleccionando cualquier `.exe`), ejecutable renombrado a `RacingHUB.exe` y compilación `win-x64` *self-contained single-file* verificada + **Lección 4** en `03-projects/learning-dotnet/04-system-tray-y-publicacion.md`.
- Interfaz de escritorio estilo Steam implementada en `RacingHUB.Desktop` (Avalonia UI + MVVM): sidebar con **iRacing**, **F1 25** y **ACC**, vista de perfil lateral con selector de apps (`.exe`), opciones por juego (`Detección automática` y `Cerrar apps automáticamente al salir`), y botones minimalistas verde (`▶ Lanzar`) y rojo (`■ Detener`) para control manual.
- **Lección 3** añadida en `03-projects/learning-dotnet/03-interfaz-avalonia-mvvm.md` y tests ampliados (7/7 pasando).
- Cierre automático movido a configuración **por simulador** (`SimulatorProfile.CloseAppsOnExit`: `false` por defecto en iRacing para evitar reinicios entre sesiones, `true` en F1 25 y ACC) + acción manual `CloseAllLaunchedApps()` para cerrar todo en 1 clic al terminar.
- Motor núcleo implementado en `RacingHUB.Core`: presets iniciales (**iRacing**, **F1 25**, **Assetto Corsa Competizione**), catálogo reutilizable de `CompanionApp` con activación por simulador, persistencia atómica en `config.json` y `SimulatorMonitorService` optimizado con `PeriodicTimer` y buffer reutilizable.
- Suite de tests unitarios añadida en `RacingHUB.Core.Tests` y **Lección 2** documentada en `03-projects/learning-dotnet/02-modelos-y-monitor-ligero.md`.
- Solución `.NET 8` creada ([`RacingHUB.sln`](../../RacingHUB.sln)) con `RacingHUB.Core`, `RacingHUB.Desktop` (Avalonia MVVM) y `RacingHUB.Core.Tests` (xUnit).
- Skills de Avalonia (`avalonia-layout-zafiro`, `avalonia-viewmodels-zafiro`) instaladas en `.agents/skills/` y excluidas de Git en `.gitignore`.
- Lección 1 añadida en `03-projects/learning-dotnet/01-solucion-y-capas.md`.
- Reglas operativas definidas en `01-system/ANTIGRAVITY.md` (uso de skills, sin push automático, prioridad en rendimiento y enfoque didáctico).
- Guía didáctica de C# y .NET creada en `03-projects/learning-dotnet/README.md`.
- Estructura inicial del proyecto creada (`01-system`, `02-context`, `03-projects`, `04-outputs`, `99-archive`).
- Documento base `01-system/ANTIGRAVITY.md` y contexto inicial en `02-context/project-brief.md`.
