# Lección 6 — Reordenación por arrastre, inicio con Windows y sonido ligero

En esta lección añadimos mejoras de experiencia de usuario manteniendo la regla de oro de **RacingHUB**: **máxima fluidez con el mínimo consumo de CPU, RAM y GPU**.

---

## 1. Reordenar juegos con el asa de 3 líneas (sin OLE Drag & Drop)

En `MainWindow.axaml`, cada fila del `ListBox` lateral incluye un pequeño agarre de 3 líneas horizontales (`≡`) en el lateral izquierdo:

- En lugar de usar el sistema pesado de arrastrar y soltar del sistema operativo (`DragDrop.DoDragDrop`), capturamos el puntero directamente con `PointerPressed`, `PointerMoved` y `PointerReleased` sobre el asa (`MainWindow.axaml.cs`).
- Cuando el puntero cruza el punto medio vertical de la fila anterior o siguiente (`TranslatePoint`), llamamos a `MainViewModel.MoveSimulator(fromIndex, toIndex)`.
- Como `Simulators` es una `ObservableCollection<SimulatorItemViewModel>`, el `ListBox` mueve la fila al instante sin recrear toda la lista.
- La escritura a disco (`config.json`) se realiza **una sola vez** al soltar el ratón (`CommitSimulatorOrder()`), evitando escrituras innecesarias mientras arrastras.

---

## 2. Inicio con Windows y arranque minimizado (`--minimized`)

En `WindowsStartupService.cs` gestionamos el arranque automático del usuario actual en el registro de Windows:

- Clave: `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` (valor `"RacingHUB"`). No requiere permisos de administrador.
- Si el usuario activa **Iniciar minimizado en la bandeja del sistema**, se registra el comando con el argumento `--minimized`.
- **Truco de rendimiento en `App.axaml.cs`:** en Avalonia, asignar `desktop.MainWindow = _mainWindow` al arrancar provoca que la ventana se cree y se renderice en GPU. Cuando llega `--minimized`, **no** asignamos `desktop.MainWindow` al inicio y solo activamos el `TrayIcon`. La ventana principal solo se enlaza y se muestra cuando el usuario hace clic en el icono de la bandeja (`RestoreMainWindow()`). Resultado: **0% de GPU y menor RAM** al iniciar Windows.

---

## 3. Sonido de confirmación en memoria (`LaunchSoundPlayer.cs`)

Cuando `SimulatorMonitorService` termina de lanzar las aplicaciones de un simulador (`launchedCount > 0`), dispara el evento `AllAppsLaunched`.

- Para evitar cargar librerías de audio pesadas o bloquear el hilo de interfaz, `LaunchSoundPlayer` genera **una sola vez** en memoria un pequeño tono doble en formato WAV PCM (~8,5 KB) y lo reproduce de forma asíncrona con la API nativa de Windows `winmm.dll` (`PlaySoundW` con `SND_MEMORY | SND_ASYNC`).
- Es opcional desde `⚙ Opciones` (`PlaySoundOnAppsLaunched`).
