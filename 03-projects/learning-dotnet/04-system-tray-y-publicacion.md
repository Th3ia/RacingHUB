# Lección 4: Bandeja del Sistema (*System Tray*) y Publicación en un solo `.exe`

En esta lección hemos añadido dos piezas clave de una app nativa de Windows de verdad: **ocultarse en la bandeja del sistema al cerrar la ventana** y **empaquetar todo en un único `RacingHUB.exe`**.

---

## 1. ¿Cómo funciona el *System Tray* sin gastar recursos?
En `src/RacingHUB.Desktop/App.axaml.cs` hemos hecho tres cosas:
1. **`desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown`:**
   Por defecto, una app de escritorio se cierra en cuanto cierras su ventana principal. Con esta línea le decimos a Avalonia que el programa **siga vivo** aunque la ventana esté oculta, y solo termine cuando el usuario pulse *"Salir de RacingHUB"* en el icono de la bandeja.
2. **Interceptar el botón `X` (`_mainWindow.Closing`):**
   Cuando haces clic en la `X`, cancelamos el cierre (`e.Cancel = true`) y llamamos a `_mainWindow.Hide()`. Al ocultarse la ventana, Avalonia deja de renderizar UI (**0% GPU**) mientras `SimulatorMonitorService` sigue vigilando tus simuladores en segundo plano (~0% CPU).
3. **Menú contextual nativo (`TrayIcon` + `NativeMenu`):**
   Añadimos acceso rápido a **Abrir RacingHUB**, **Cerrar apps lanzadas** (ideal al terminar iRacing) y **Salir de RacingHUB**.

---

## 2. ¿Qué significa publicar como *Self-Contained Single File*?
Cuando compilamos en modo `Debug`, .NET genera decenas de archivos `.dll`. Para que puedas ejecutar la app en Windows con un simple doble clic (incluso si no tienes .NET instalado), usamos `dotnet publish`:

```bash
dotnet publish src/RacingHUB.Desktop/RacingHUB.Desktop.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish/win-x64
```

* `-c Release`: Activa todas las optimizaciones de velocidad del compilador de C#.
* `-r win-x64`: Compila específicamente para Windows 64-bit (¡incluso desde Linux!).
* `--self-contained true`: Incluye dentro el motor de .NET 8 para que no dependa de nada instalado en tu PC.
* `-p:PublishSingleFile=true`: Empaqueta todo en un solo archivo `RacingHUB.exe`.
