# Lección 1: La solución `RacingHUB.sln` y la arquitectura en capas

En este paso hemos creado el esqueleto real del programa en C#/.NET. Vamos a ver qué es cada carpeta y archivo que ha aparecido en el repositorio y **por qué** está organizado así.

---

## 1. La estructura de carpetas
```text
RacingHUB/
├── RacingHUB.sln                  <-- El "mapa" general que agrupa todo
├── src/                           <-- Código fuente de la aplicación
│   ├── RacingHUB.Core/            <-- El cerebro (sin interfaz gráfica)
│   └── RacingHUB.Desktop/         <-- La ventana de Avalonia UI (la cara visible)
└── tests/                         <-- Pruebas automáticas
    └── RacingHUB.Core.Tests/      <-- Tests unitarios para comprobar que Core funciona
```

### ¿Por qué separar `src/` y `tests/`?
Es una convención estándar en .NET: mantiene el código que llega al usuario final (`src/`) separado del código que solo sirve para verificar que todo funciona bien (`tests/`).

---

## 2. Qué hace cada proyecto (`.csproj`)

### `RacingHUB.Core` (`classlib` = Biblioteca de clases)
* **No es un ejecutable** (`.exe`), sino una librería (`.dll`) que contiene las reglas del negocio:
  * Qué es un perfil de simulador (ej. iRacing + SimHub + CrewChief).
  * Cómo detectar si un juego se ha abierto.
  * Cómo lanzar o cerrar programas en segundo plano.
* **Ventaja clave de rendimiento y portabilidad:** Como `Core` no depende de Avalonia ni de botones, es rapidísimo, fácil de testear y si el día de mañana añadimos soporte para Linux o macOS, `Core` se reutiliza al 100%.

### `RacingHUB.Desktop` (`avalonia.mvvm` = App de escritorio con patrón MVVM)
* Es el **punto de entrada** (el `.exe` que abrirá el usuario).
* Tiene una **referencia** hacia `RacingHUB.Core` (puede usar sus clases, pero `Core` nunca sabe que `Desktop` existe).
* Usa el patrón **MVVM** (*Model - View - ViewModel*), el estándar de Avalonia:
  * **View (`.axaml`):** El diseño visual en XML (botones, listas, textos).
  * **ViewModel (`.cs`):** El "intermediario" que conecta lo que ve el usuario en la pantalla con la lógica de `Core`.
  * **Model:** Los datos reales (vienen de `RacingHUB.Core`).

### `RacingHUB.Core.Tests` (`xunit`)
* Permite escribir pruebas automáticas (por ejemplo: *"si añado 2 apps a un perfil y guardo, al cargar vuelven a estar las 2"*).
* Así verificamos que todo funciona sin tener que abrir la ventana gráfica ni lanzar iRacing cada vez que cambiamos una línea de código.

---

## 3. Comandos `.NET` que acabamos de usar
Para que te familiarices con la terminal de .NET (`dotnet` CLI):
* `dotnet new sln` → Crea el archivo `.sln`.
* `dotnet new classlib` / `avalonia.mvvm` / `xunit` → Crea cada proyecto `.csproj` desde una plantilla.
* `dotnet sln add ...` → Conecta los proyectos dentro de la solución.
* `dotnet add ... reference ...` → Le dice a `Desktop` y `Tests` que pueden usar el código de `Core`.
* `dotnet build` y `dotnet test` → Compilan todo el código y ejecutan las pruebas automáticas.
