# Lección 7 — Instancia única con `Mutex` y aviso nativo

Para evitar que al abrir `RacingHUB.exe` varias veces se lancen procesos duplicados (que competirían por el mismo `config.json` y duplicarían el icono en la bandeja), usamos un **Mutex con nombre del sistema operativo**.

---

## 1. ¿Qué es un `Mutex` con nombre?

Un `Mutex` (*Mutual Exclusion*) es un primitivo de sincronización del sistema operativo. Cuando le damos un nombre (`Local\Th3ia.RacingHUB.SingleInstance`):

- El **primer proceso** que ejecuta `new Mutex(initiallyOwned: true, MutexName, out bool createdNew)` recibe `createdNew = true`.
- Si el usuario vuelve a hacer doble clic en `RacingHUB.exe`, el **segundo proceso** intenta crear el mismo `Mutex` y recibe `createdNew = false`.
- Al usar el prefijo `Local\`, el bloqueo aplica a la sesión del usuario actual de Windows y no requiere permisos de administrador.
- Si el primer proceso se cierra o falla, el sistema operativo libera automáticamente el `Mutex` para que puedas volver a abrir RacingHUB.

---

## 2. Comprobación antes de arrancar Avalonia (`0%` GPU extra)

En `Program.cs`, la comprobación con `SingleInstanceGuard.TryAcquire()` se ejecuta **antes** de `BuildAvaloniaApp()`:

- Si ya existe una instancia, el segundo proceso ni siquiera inicializa Avalonia ni carga la interfaz gráfica.
- Muestra un diálogo nativo ligero de Windows (`MessageBoxW` de `user32.dll`) con el mensaje **"RacingHUB ya está iniciado."** y termina inmediatamente.
