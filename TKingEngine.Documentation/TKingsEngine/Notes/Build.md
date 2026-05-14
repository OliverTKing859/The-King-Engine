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
- Enums (KeyCode, MouseBottun, ...)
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

- KENNT NUR Abstraction
- UND WRAPPER ODER GRAPHIC APIs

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

- DARF NIX VON WRAPPER ODER GRAPHIC APIs WISSEN
- Kennt nicht Infrastructure

Ist der Start der Engine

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
    TKEA[TKingEngine.Abstraction] 
    --> TKEC(TKingEngine.Core) 
    --> TKEM(TKingEngine.Modules) 
    --> TKMR(TKingEngine.Root) 
    --> G{CyA / GAME}

    TKEA --> TKEM
    TKEA --> TKMR
    TKEC --> TKMR

    TKEA --> G

    TKEI([TKingEngine.Infrastructure]) --implementiert--> TKEA
    
    style G     fill:#0F6E56,stroke:#5DCAA5,color:#5DCAA5
    style TKMR  fill:#3d1f0f,stroke:#a0522d,color:#c8845a
    style TKEM  fill:#185FA5,stroke:#85B7EB,color:#85B7EB
    style TKEC  fill:#3C3489,stroke:#AFA9EC,color:#AFA9EC
    style TKEA  fill:#7a0000,stroke:#E24B4A,color:#F88B8A
    style TKEI  fill:#993C1D,stroke:#F0997B,color:#F0997B
```