# Lección 3: Interfaz estilo Steam en Avalonia UI y el patrón MVVM

En esta lección hemos conectado el motor de `RacingHUB.Core` con una interfaz de escritorio real en `src/RacingHUB.Desktop/` usando **Avalonia UI** y **CommunityToolkit.Mvvm**.

---

## 1. Cómo funciona MVVM (sin liar la interfaz con la lógica)
En Avalonia dividimos la interfaz en dos partes que se hablan mediante **Data Binding** (`{Binding ...}`):

1. **La Vista (`Views/MainWindow.axaml`):**
   Solo describe *qué se dibuja* (el menú lateral izquierdo con tus juegos y el panel derecho con el perfil del juego seleccionado). No tiene lógica de procesos ni bucles.
2. **Los ViewModels (`ViewModels/`):**
   * `MainViewModel.cs`: Guarda la lista de simuladores (`ObservableCollection<SimulatorItemViewModel>`), cuál tienes seleccionado (`SelectedSimulator`) y los comandos de los botones verde y rojo.
   * `SimulatorItemViewModel.cs`: Representa cada juego en la lista (nombre, si está en ejecución y sus checkboxes de opciones).
   * `CompanionAppItemViewModel.cs`: Representa cada app externa (Fanatec, SimHub, Overlay) y su checkbox para el juego seleccionado.

---

## 2. La magia de `[ObservableProperty]` y `[RelayCommand]`
Usamos `CommunityToolkit.Mvvm` para ahorrar muchísimo código repetitivo:
* Cuando marcas un campo con **`[ObservableProperty]`** (por ejemplo `private string _statusMessage;`), el compilador de C# genera automáticamente la propiedad `StatusMessage` que avisa a Avalonia cada vez que cambia el texto, actualizando la barra inferior al instante.
* Cuando marcas un método con **`[RelayCommand]`** (por ejemplo `LaunchSelectedSimulatorApps()`), el compilador genera el comando `LaunchSelectedSimulatorAppsCommand` que conectamos directamente al botón verde en XAML (`Command="{Binding LaunchSelectedSimulatorAppsCommand}"`).

---

## 3. Hilos de ejecución y `Dispatcher.UIThread.Post`
Un detalle muy importante en apps de escritorio en .NET:
* `SimulatorMonitorService` corre en un **hilo en segundo plano** (para no congelar la ventana ni gastar CPU).
* En Avalonia (igual que en WPF o WinUI), **solo el hilo principal de la UI puede modificar controles visibles** (como cambiar el puntito verde de iRacing o el mensaje de estado).
* Por eso en `MainViewModel.cs`, cuando el monitor dispara un evento (`SimulatorStarted`, `AppLaunched`, etc.), usamos `Dispatcher.UIThread.Post(...)` para enviar la actualización de forma segura al hilo visual.
