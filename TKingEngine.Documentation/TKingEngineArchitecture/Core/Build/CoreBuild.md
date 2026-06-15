# TKingEngine — Architektur

## Überblick

TKingEngine ist nach einem strikten Schichtenmodell aufgebaut. Jede Schicht hat eine klar definierte Aufgabe und darf nur bestimmte andere Schichten kennen. Verstöße dagegen sind keine Stilfrage — sie brechen die Architektur.

| Schicht         | Frage        | Kurzformel                            |
|-----------------|--------------|---------------------------------------|
| Abstractions    | **WAS**      | Verträge (Contracts)                  |
| Core            | **WANN**     | Herz der Engine                       |
| Modules         | **WIE**      | Bausteine der Engine                  |
| Infrastructure  | **WOMIT**    | Übersetzer zu externer Technik        |
| Root            | **WER**      | Zünder / Composition Root             |
| Game (CyA, ...) | **WARUM**   | Spiellogik                            |

---

## Abstractions

**Abstractions** enthält ausschließlich Verträge — keine Logik, keine Abhängigkeiten, keine konkreten Klassen.

Erlaubt:
- Interfaces (`IRenderer`, `IMesh`, `IShaderProgram`, ...)
- Enums (`KeyCode`, `MouseButton`, ...)
- Structs, DTOs, Records (reine Datenstrukturen)
- Abstrakte Basisklassen (ohne Logik)

Nicht erlaubt:
- Jegliche Logik
- Abhängigkeiten auf andere Engine-Schichten
- Konkrete Klassen oder Implementierungen

> Abstractions darf von keiner anderen Engine-Schicht wissen. Sie ist die Basis, auf der alle anderen aufbauen.

---

## Core

**Core** ist das Herz der Engine. Hier laufen Lifecycle, Game Loop, Events, Time und Window-Abstraktion ab — aber ausschließlich auf Basis von Abstractions.

Kennt:
- Abstractions ✅

Nicht erlaubt:
- Infrastructure (kein Vulkan, kein OpenGL, kein Silk.NET)
- Modules
- Root
- Game-Logik

```csharp
// ✅ Erlaubt in Core
IRenderContext context;

// ❌ Verboten in Core
OpenGLRenderContext context; // Das gehört in Infrastructure
```

> Core ist das Gehirn der Engine — ohne Körper. Es weiß, was getan werden muss, aber nicht womit.

---

## Modules

**Modules** sind die Bausteine der Engine. Sie übersetzen und verwalten: aus dem rohen Vulkan-Paket wird ein `TextureManager`, ein `MeshManager`, ein `ShaderManager`. Hier leben auch Camera-Logik und alle weiteren Engine-Features.

Kennt:
- Abstractions ✅
- Core ✅

Nicht erlaubt:
- Infrastructure (kein Vulkan, kein OpenGL, kein Silk.NET — keine Ausnahmen)
- Root
- Game-Logik

> Modules = Feature-Logik auf Engine-Ebene, unabhängig von der konkreten Technik.

---

## Infrastructure

**Infrastructure** ist der Übersetzer zwischen Engine-Verträgen und externer Technik. Sie implementiert die Interfaces aus Abstractions mit konkreten Bibliotheken.

Kennt:
- Abstractions ✅
- Externe Libraries (Vulkan, OpenGL, Silk.NET, Dateisystem, Audio, ...) ✅

Nicht erlaubt:
- Core
- Modules
- Root
- Game-Logik

```csharp
// ✅ Typisches Infrastructure-Muster
class OpenGLShaderProgram : IShaderProgram { ... }
class VulkanRendererBackend : IRendererBackend { ... }
class SilkNetWindow : IWindow { ... }
```

> Infrastructure = "Wie wird etwas umgesetzt." Sie kennt die Außenwelt, aber nicht den Rest der Engine.

---

## Root

**Root** ist der Zünder der Engine — der Composition Root. Er ist die einzige Schicht, die alle anderen zusammenbringt und konkrete Implementierungen erzeugen darf.

Kennt:
- Abstractions ✅
- Core ✅
- Modules ✅
- Infrastructure ✅

Root hat zwei klar getrennte Bereiche:

### EngineOrchestrator

`EngineOrchestrator.cs` koordiniert den Engine-Startup. Sie verwendet **nur Core und Abstractions** als direkte using-Abhängigkeiten — keine Modules, keine Infrastructure.

Was sie darf: Module registrieren über `TKingEngine.Root.Modules`:

```csharp
Add(new CoreModule(logger));
Add(new WindowModule(logger));
Add(new InputModule(logger));
Add(new CursorModule(logger));
Add(new RendererModule(logger));
```

### TKingEngine.Root.Modules

Die Klassen unter `Root.Modules` sind die Registrierungslogik für die einzelnen Module — sie aktivieren und disposen Module. Diese dürfen `TKingEngine.Modules` als using verwenden.

Was Root **nicht** darf:
- Game-Logik kennen

Root gibt nach der Initialisierung **nur Interfaces oder Manager** an die restliche Engine weiter — keine konkreten Klassen.

```csharp
// ✅ Root erzeugt konkret, gibt aber nur Interface weiter
IWindow window = new SilkNetWindow(config);

// ❌ Root gibt konkrete Klasse nach außen
SilkNetWindow window = new SilkNetWindow(config); // niemals so weitergeben
```

> Root ist die einzige Stelle, an der alles zusammenkommt. Danach herrscht wieder Schichtentrennung.

---

## Game (CyA, ...)

**Das Game** kennt die Engine, aber die Engine kennt das Game nicht.

Kennt:
- Abstractions ✅
- Modules (als Facade) ✅
- Core — nur in seltenen, begründeten Ausnahmefällen ✅

Nicht erlaubt:
- Infrastructure
- Root
- Engine-interne Implementierungsdetails

Die Engine weiß nichts von `CyA`, `Player` oder spielspezifischer Gameplay-Logik. Das ermöglicht, dieselbe Engine für mehrere Spiele zu verwenden.

---

## Abhängigkeitsdiagramm

```mermaid
graph TD
    G[CyA / GAME]
    TKMR[TKingEngine.Root]
    TKEC[TKingEngine.Core]
    TKEM[TKingEngine.Modules]
    TKEI[TKingEngine.Infrastructure]
    TKEA[TKingEngine.Abstractions]

    G --> TKMR

    TKEA --> TKMR
    TKEC --> TKMR
    TKEM --> TKMR
    TKEI --> TKMR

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

---

## Kurzreferenz: Was darf was kennen?

| Schicht         | Abstractions | Core | Modules | Infrastructure | Root | Game |
|-----------------|:---:|:---:|:---:|:---:|:---:|:---:|
| Abstractions    | —   | ❌  | ❌  | ❌  | ❌  | ❌  |
| Core            | ✅  | —   | ❌  | ❌  | ❌  | ❌  |
| Modules         | ✅  | ✅  | —   | ❌  | ❌  | ❌  |
| Infrastructure  | ✅  | ❌  | ❌  | —   | ❌  | ❌  |
| Root            | ✅  | ✅  | ✅  | ✅  | —   | ❌  |
| Game            | ✅  | (¹) | ✅  | ❌  | ❌  | —   |

(¹) Game darf Core nur in begründeten Ausnahmefällen verwenden.