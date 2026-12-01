# Contexto del Proyecto — RacingHUB

## 1. La Idea
**RacingHUB** es una aplicación nativa de escritorio (C# / .NET) diseñada para centralizar y automatizar todas las herramientas que un piloto usa en conjunto al competir en simracing (software del volante/base, overlays, SimHub, CrewChief, telemetría, etc.).

El objetivo es eliminar el proceso manual de abrir cada programa uno a uno antes de correr y cerrarlos uno a uno al terminar para cambiar de juego o trabajar.

## 2. Propuesta de Valor y Requisitos Clave
- **UI sencilla y directa:** vincular/añadir fácilmente las aplicaciones asociadas a cada simulador o perfil general.
- **Detección automática del juego:** cuando el usuario inicia un simulador (iRacing, ACC, LMU, etc.), RacingHUB lo detecta automáticamente.
- **Lanzamiento en segundo plano:** abre de forma automática las apps vinculadas sin estorbar al usuario.
- **Cierre / limpieza ordenada:** facilita cerrar o gestionar las apps lanzadas cuando termina la sesión de simracing.

## 3. Público Objetivo
Simracers en Windows que utilizan múltiples utilidades en paralelo (bases Direct Drive, dashboards, overlays, telemetría, audio/spotter) y buscan comodidad ("Quality of Life").
