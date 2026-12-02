# Aprendiendo C# y .NET con RacingHUB

Esta carpeta irá recogiendo de forma **didáctica y paso a paso** los conceptos de **C#** y **.NET** que vayamos aplicando en RacingHUB, para que puedas entender qué hace cada pieza del proyecto aunque partas de cero.

---

## 0. Conceptos básicos antes de empezar

### ¿Cuál es la diferencia entre C# y .NET?
* **C# (C-Sharp):** Es el **lenguaje de programación** (la sintaxis con la que escribimos: clases, métodos, `if`, `async/await`, etc.).
* **.NET (actualmente .NET 8 / .NET 9):** Es la **plataforma y caja de herramientas** sobre la que corre C#. Incluye el motor de ejecución (CLR), el compilador y miles de librerías ya hechas (para abrir procesos en Windows, leer archivos JSON, crear ventanas, hacer peticiones HTTP, etc.).

### ¿Cómo se organiza un proyecto en .NET?
En lugar de archivos sueltos, .NET usa dos archivos clave de estructura:
1. **`.sln` (Solution / Solución):** Es la "carpeta lógica" que agrupa todo el producto (por ejemplo `RacingHUB.sln`). Una solución puede contener varios proyectos dentro.
2. **`.csproj` (C# Project):** Define **un módulo o aplicación** concreta (sus dependencias, versión de .NET, si es una librería o una app de escritorio).
   * En RacingHUB separaremos el código en proyectos distintos dentro de la misma solución:
     * `RacingHUB.Core`: lógica pura (detectar juegos, lanzar apps, guardar perfiles). No sabe nada de botones ni ventanas.
     * `RacingHUB.Desktop`: la interfaz gráfica (ventanas, botones, icono en la bandeja de Windows).

### ¿Por qué insistimos tanto en el rendimiento aquí?
Tu app va a estar abierta **mientras juegas a iRacing o ACC**. Si RacingHUB consume mucha CPU o crea basura en memoria constantemente, el *Garbage Collector* (el recolector automático de memoria de .NET) puede provocar micro-tirones (*stuttering*) en el simulador. Por eso:
* Evitamos bucles rápidos consultando procesos cada milisegundo (usamos eventos del sistema o intervalos suaves y ligeros).
* Usamos `async / await` para que la interfaz nunca se congele al abrir o cerrar programas.

---

## Índice de avances y lecciones
*(Se irá ampliando conforme construyamos cada módulo)*

1. **Lección 0 (este archivo):** Qué son C#, .NET, `.sln` y `.csproj`, y por qué cuidamos el rendimiento.
2. [**Lección 1 (`01-solucion-y-capas.md`)**](01-solucion-y-capas.md): Creación de la solución `RacingHUB.sln` y arquitectura en capas (`Core` + `Desktop` + `Tests`).
3. [**Lección 2 (`02-modelos-y-monitor-ligero.md`)**](02-modelos-y-monitor-ligero.md): Modelos de datos, interfaces y monitor ligero de procesos sin gastar CPU.
4. [**Lección 3 (`03-interfaz-avalonia-mvvm.md`)**](03-interfaz-avalonia-mvvm.md): Interfaz estilo Steam en Avalonia UI, patrón MVVM (`[ObservableProperty]`, `[RelayCommand]`) y `Dispatcher.UIThread`.
5. [**Lección 4 (`04-system-tray-y-publicacion.md`)**](04-system-tray-y-publicacion.md): Icono en la bandeja de Windows (*System Tray*), ocultado al cerrar y publicación en un solo `RacingHUB.exe`.
6. [**Lección 5 (`05-iconos-win32-y-cache-explorer.md`)**](05-iconos-win32-y-cache-explorer.md): Diferencia entre `Window.Icon` (XAML) y `<ApplicationIcon>` (recurso PE Win32 del `.exe`), formato `.ico` multi-resolución y refresco de caché en Windows 11 (`AppUserModelID` + `SHChangeNotify`).
