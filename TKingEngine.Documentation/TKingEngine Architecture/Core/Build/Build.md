# Build

## Architektur Mind

| ***System***	   | **Definition**	|
|---|---|
| *Abstractions*   | **WAS**		|
| *Core*		   | **WANN**		|
| *Modules*		   | **WIE**		|
| *Infrastructure* | **WOMIT**		|
| *Root*           | **WER**		|
| *CyA*			   | **WARUM**		|

## Abstractions

- Interfaces (IRenderer, IMesh, ...)
- Enums (KeyCode, MouseButton, ...)
- kleine pure Datenstrukturen (DTOs / Records)

**WICHTIG**

- KEINE Logik
- KEINE Abhängigkeiten
- KEINE konkreten Klassen

- DARF GARNIX VON DEN ANDEREN EBENEN WISSEN

*Abstractions = Verträge (Contracts)*

## Core

- kennt NUR Abstractions
- enthält Engine Logik (aber generisch!)

- DARF NIX VON DEN ANDEREN KENNEN AUßER ABSTRACTION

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

- KENNT Core
- KENNT Abstractions

- SONST NIX WEITER

Modules dürfen NICHT:
- OpenGL
- Vulkan
- DirectX12
- konkrete Renderer
- Datei-Loader etc.

*Modules = Feature-Logik (engine-Level), aber unabhängig von Technik*

## Infrastructure

- kennt Abstractions
- kennt externe Libraries
- implementiert Engine Contracts

Beispiele:
- Vulkan
- OpenGL
- Silk.NET
- Dateisystem
- Audio API

### Beispiel

```csharp
class OpenGLShaderProgram : IShaderprogram
```

---

*Infrastructure = "Wie wird etwas umgesetzt"*

## Root
Root ist der Composition Root der Engine.

Aufgaben:

- Module registrieren
- konkrete Implementierungen erzeugen
- Abhängigkeiten verdrahten
- Engine Startup koordinieren

Root darf kennen:

- Abstractions
- Core
- Modules
- Infrastructure

Root ist die EINZIGE Schicht,
die konkrete Infrastructure-Implementierungen
direkt erzeugen darf.

Beispiele:

✔ VulkanRendererBackendFactory
✔ SilkNetWindow
✔ SilkNetInputContext

Root gibt danach nur Interfaces oder Manager
an die restliche Engine weiter.

## Game (CyA, ...)

- kennt NUR Abstractions
- CORE / MODULE als Facade

Engine kennt Nicht:

- CyA
- Player
- spezifische Game-Logik / Gameplay

## Pipeline

- *Wiederverwendbarkeit*
- *mehrere Spiele mit einer Engine*

```mermaid
graph TD

    G[CyA / GAME]

    TKMR[TKingEngine.Root]

    TKEC[TKingEngine.Core]
    TKEM[TKingEngine.Modules]
    TKEI[TKingEngine.Infrastructure]

    TKEA[TKingEngine.Abstractions]

    %% Game startet Engine
    G --> TKMR

    %% Root verdrahtet alles
    TKEA --> TKMR
    TKEC --> TKMR
    TKEM --> TKMR
    TKEI --> TKMR

    %% Interne Engine-Abhängigkeiten
    TKEA --> TKEC
    TKEA --> TKEM
    TKEA --> TKEI

    TKEC --> TKEM

    style G     fill:#0F6E56,stroke:#5DCAA5,color:#5DCAA5
    style TKMR  fill:#3d1f0f,stroke:#a0522d,color:#c8845a
    style TKEM  fill:#185FA5,stroke:#85B7EB,color:#85B7EB
    style TKEC  fill:#3C3489,stroke:#AFA9EC,color:#AFA9EC
    style TKEA  fill:#7a0000,stroke:#E24B4A,color:#F88B8A
    style TKEI  fill:#993C1D,stroke:#F0997B,color:#F0997B
```