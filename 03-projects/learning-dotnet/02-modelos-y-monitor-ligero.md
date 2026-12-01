# Lección 2: Modelos de datos, Interfaces y el Monitor Ligero de Procesos

En esta lección hemos construido el **cerebro real** de RacingHUB dentro de `src/RacingHUB.Core/`, configurado con tus 3 simuladores iniciales (**iRacing**, **F1 25** y **Assetto Corsa Competizione**) y un sistema de apps reutilizables.

---

## 1. ¿Por qué separar las apps en un catálogo y enlazarlas por `Guid`?
Fíjate en tu caso real:
* **iRacing** usa: Fanatec + SimHub + Overlay.
* **F1 25** y **ACC** usan: Fanatec + SimHub.

Si guardáramos la ruta de `SimHubWPF.exe` repetida dentro de cada simulador, tendrías que configurarla 3 veces. En su lugar:
* `CompanionApp` (`Models/CompanionApp.cs`) guarda cada programa **una sola vez** con un identificador único (`Guid`).
* `SimulatorProfile` (`Models/SimulatorProfile.cs`) solo guarda una lista de IDs (`EnabledAppIds`) con las apps activadas para ese juego.

Además, `CompanionApp` es un **`record`** de C# (una clase moderna pensada para representar datos limpios e inmutables).

---

## 2. Interfaces (`Abstractions/`): el secreto para poder hacer tests y soportar varios sistemas
Hemos creado 3 contratos (`interface`):
* `IProcessInspector` → Pregunta al sistema operativo qué procesos están abiertos.
* `IAppProcessController` → Abre o cierra programas externos.
* `IConfigurationStore` → Guarda y carga `config.json`.

**¿Por qué usar interfaces en vez de llamar directamente a `Process.Start(...)` dentro del monitor?**
1. **Tests instantáneos:** En `SimulatorMonitorServiceTests.cs` sustituimos las interfaces por versiones falsas (`FakeProcessInspector` y `FakeAppProcessController`). Así probamos en menos de 1 milisegundo qué pasa cuando arranca iRacing, F1 25 o ACC sin necesidad de tener esos juegos instalados.
2. **Portabilidad futura:** El día que quieras optimizar algo específico de Windows o Linux, solo cambias la implementación de la interfaz sin tocar `SimulatorMonitorService`.

---

## 3. Trucos de rendimiento que hemos aplicado en `SimulatorMonitorService`
Recordando nuestra regla de oro (**consumo mínimo en segundo plano**):

1. **`PeriodicTimer` en vez de bucles bloqueantes:**
   En .NET 8, `PeriodicTimer` duerme de forma asíncrona (`await timer.WaitForNextTickAsync(...)`) durante 2 segundos (`PollingIntervalMs = 2000`) sin ocupar un hilo de CPU.
2. **Reutilización de memoria (`_runningProcessBuffer`):**
   En lugar de crear una lista nueva de procesos cada 2 segundos (lo que despierta al *Garbage Collector*), creamos un único `HashSet<string>` al arrancar y hacemos `buffer.Clear()` en cada ciclo. Además, consultar un `HashSet` es instantáneo (`O(1)`).
3. **Liberación de handles del sistema (`using (process)`):**
   En `SystemProcessInspector.cs`, cada objeto `Process` que devuelve Windows consume un *handle* del sistema operativo. Si no se envuelve en `using (process)`, tras horas de uso habría fuga de recursos. Con `using`, se libera al instante.
4. **Cierre respetuoso (`_launchedAppIds`):**
   El monitor apunta qué apps lanzó **él mismo**. Si tú ya tenías SimHub abierto manualmente antes de entrar a F1 25, RacingHUB ni lo vuelve a abrir ni te lo cierra a la fuerza al salir del juego. Y cuando sí cierra una app, primero pide cierre limpio (`CloseMainWindow()`) para que no pierda configuración.
