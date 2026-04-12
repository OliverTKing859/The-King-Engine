# Build

## Architektur Mind

| ***System***	   | **Definition**	|
|---|---|
| *Abstractions*   | **WAS**		|
| *Core*		   | **WANN**		|
| *Modules*		   | **WIE**		|
| *Infrastructure* | **WOMIT**		|
| *CyA*			   | **WARUM**		|

## Abstractions

- Interfaces (IRenderer, IMesh, ...)
- Enums (KeyCode, MouseBottun, ...)
- kleine pure Datenstrukturen (DTOs / Records)

**WICHTIG**

- KEINE Logik
- KEINE Abhängigkeiten
- KEINE konkreten Klassen

*Abstractions = Verträge (Contracts)*

## Core

- kennt Abstractions
- enthält Engine Logik (aber generisch!)
- darf keine Infrastruktur kennen

**WICHTIG** Core darf Nicht:

- OpenGL, Vulkan, DirectX12
- Window.API (konkret)
- Dateisystem
- konkrete Implementierungen

### Beispiel

```csharp
✅ IRenderContext // nur Abstractions

❌ OpenGLRenderContext // (das ist Infrastructure)
```
*Core = Gehirn der Engine (ohne Körper)*

## Modules

- kennt Core
- kennt Abstractions

Modules dürfen NICHT:
- OpenGL
- Vulkan
- DirectX12
- konkrete Renderer
- Datei-Loader etc.

*Modules = Feature-Logik (engine-Level), aber unabhängig von Technik*

## Infrastructure

- kennt Abstraction

Infrastructure implementiert
- Interfaces aus Abstractions

### Beispiel

```csharp
class OpenGLShaderProgram : IShaderprogram
```

---

*Infrastructure = "Wie wird etwas umgesetzt"*

## Game (CyA, ...)

- kennt Abstractions
- Core
- Modules
- Infrastructure

Engine kennt Nicht:

- CyA
- Player
- spezifische Game-Logik / Gameplay

## Pipeline

- *Wiederverwendbarkeit*
- *mehrere Spiele mit einer Engine*

```mermaid
graph TD
	A[GAME / CyA] --> B[MODULES]
	B[MODULES] --> C[CORE]
	C[CORE] --> D[ABSTRACTIONS]
	E[INFRASTRUCTURE] --implementiert--> D[ABSTRACTIONS]
```