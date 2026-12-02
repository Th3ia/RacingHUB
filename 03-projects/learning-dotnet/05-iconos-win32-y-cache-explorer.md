# Lección 5: Iconos Nativos en Windows (`.csproj` vs XAML) y Caché del Explorador

Cuando pusimos `Icon="..."` en nuestra ventana de Avalonia pero el archivo `RacingHUB.exe` y la **barra de tareas de Windows 11** seguían mostrando el icono genérico blanco y azul de programa sin icono, nos topamos con una diferencia fundamental de cómo funciona Windows por dentro.

---

## 1. Dos iconos distintos: el de la Ventana (`WM_SETICON`) vs el del Ejecutable (`PE Resource`)

En una aplicación de escritorio para Windows existen **dos niveles independientes** donde se define el icono:

1. **Nivel de ventana en Avalonia (`Window.Icon` en `.axaml` / `.cs`):**
   * Se carga desde los recursos internos de Avalonia (`avares://RacingHUB/Assets/racinghub.ico`) **cuando el programa ya ha arrancado**.
   * Internamente, Avalonia envía el mensaje Win32 `WM_SETICON` a la ventana para pintar el icono pequeño de la barra de título.
2. **Nivel del ejecutable `.exe` (`<ApplicationIcon>` en `.csproj`):**
   * Windows Explorer (el escritorio, la carpeta `Descargas`, el Administrador de Tareas y **la barra de tareas de Windows 11**) **no ejecuta tu código C#** para saber qué icono tiene `RacingHUB.exe`: lee directamente la cabecera binaria del archivo `.exe` (la tabla de recursos Win32 `.rsrc`, tipos `RT_ICON` y `RT_GROUP_ICON`).
   * Si en `RacingHUB.Desktop.csproj` falta `<ApplicationIcon>`, el compilador genera un `.exe` sin tabla `RT_GROUP_ICON` y Windows 11 le asigna el icono genérico por defecto.

La solución en [`RacingHUB.Desktop.csproj`](../../src/RacingHUB.Desktop/RacingHUB.Desktop.csproj) es añadir una sola línea dentro de `<PropertyGroup>`:

```xml
<ApplicationIcon>Assets/racinghub.ico</ApplicationIcon>
```

Con eso, al hacer `dotnet publish` en Windows, MSBuild inyecta todas las resoluciones del `.ico` (`16x16`, `24x24`, `32x32`, `48x48`, `64x64`, `128x128` y `256x256`) directamente dentro del binario `RacingHUB.exe`.

---

## 2. ¿Por qué un archivo `.ico` lleva 7 tamaños dentro?

Un `.png` normal solo tiene un tamaño fijo. Si Windows tuviera que reducir una imagen de `256x256` a `24x24` píxeles en tiempo real usando un algoritmo rápido, los bordes se verían borrosos o dientes de sierra en la barra de tareas.

Un archivo `.ico` profesional de Windows es en realidad un **contenedor** con varias imágenes pre-escaladas con suavizado de alta calidad:
* `16x16`: Bandeja del sistema (*System Tray*) y barra de título al 100% de escala.
* `24x24` y `32x32`: Barra de tareas de Windows 11 (100% - 150% DPI).
* `48x48` a `256x256`: Iconos grandes en el Escritorio y el Explorador de archivos.

---

## 3. El truco de la caché de Windows (`AppUserModelID` + `SHChangeNotify` con P/Invoke)

Windows tiene una optimización agresiva: la primera vez que abres `Descargas\RacingHUB.exe` sin icono, guarda ese "icono vacío" en una base de datos oculta (`iconcache_*.db`) asociada a esa ruta exacta. Si luego descargas una versión nueva de `RacingHUB.exe` encima del mismo archivo, Windows puede seguir mostrando el icono viejo en caché.

Para evitarlo sin consumir nada de CPU, en [`Program.cs`](../../src/RacingHUB.Desktop/Program.cs) hacemos dos llamadas nativas a `shell32.dll` (usando **P/Invoke**, el puente de C# hacia la API C de Windows) justo antes de abrir la ventana:

1. **`SetCurrentProcessExplicitAppUserModelID("Th3ia.RacingHUB")`:** Le da a nuestra app una identidad propia y limpia ante la barra de tareas de Windows 11, independiente de la caché antigua de la ruta del `.exe`.
2. **`SHChangeNotify(SHCNE_UPDATEITEM, ...)`:** Le avisa al Explorador de Windows de que el archivo `RacingHUB.exe` en disco ha cambiado para que refresque su miniatura al instante (`< 0.2 ms` solo al arrancar, `0%` CPU después).
