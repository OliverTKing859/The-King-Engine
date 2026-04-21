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
- Hat einen Wrapper für Silk.Net.Math

### Beispiel

```csharp
class OpenGLShaderProgram : IShaderprogram
```

---

*Infrastructure = "Wie wird etwas umgesetzt"*

## Root

- Darf nix von Wrappern wissen

Ist der Start der Engine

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
	A{CyA} --> B(TKingEngine.Root) --> C(TKingEngine.Modules) --> D(TKingEngine.Core) --> E[TKingEngine.Abstraction]
	F([TKingEngine.Infrastructure]) --implementiert--> E
	C --> E
    
    style A fill:#0F6E56,stroke:#5DCAA5,color:#5DCAA5
    style B fill:#3d1f0f,stroke:#a0522d,color:#c8845a
    style C fill:#185FA5,stroke:#85B7EB,color:#85B7EB
    style D fill:#3C3489,stroke:#AFA9EC,color:#AFA9EC
    style E fill:#7a0000,stroke:#E24B4A,color:#F88B8A
    style F fill:#993C1D,stroke:#F0997B,color:#F0997B
```