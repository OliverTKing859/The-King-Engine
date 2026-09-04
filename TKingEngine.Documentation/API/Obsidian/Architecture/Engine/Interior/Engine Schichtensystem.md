---
Datum: 02.08.2026
Aktualisiert: 18.08.2026
Siehe auch:
  - "[[Engine Architektur]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Lifecycle]]"
  - "[[Engine Module Lifecycle]]"
  - "[[Engine Threading]]"
tags:
  - Documentation
  - Engine
  - TKE
  - Module
  - Layer
Architektur: "4.0"
---


# Layers

Die TKingEngine ist in klar voneinander getrennte Layer organisiert. Jeder Layer besitzt eine definierte Verantwortung, eigene Sichtbarkeitsgrenzen und möglichst eindeutige Abhängigkeiten.

Mit **Architecture 4.0** wurde der bisherige `TKE.Abstraction`-Layer vollständig abgelöst und in zwei unterschiedliche Konzepte aufgeteilt:

- **`TKE.API`** – öffentliche Verträge für Anwendungen und Spiele
    
- **`TKE.Internal`** – interne Verträge für die Engine selbst
    

Damit wird zwischen **öffentlicher Nutzung** und **interner Engine-Kommunikation** unterschieden.

> **Grundprinzip:**  
> Ein Typ soll nur dann `public` sein, wenn er außerhalb seiner zuständigen Engine-Assembly tatsächlich benötigt wird. Auch innerhalb öffentlicher Klassen müssen nicht automatisch alle Methoden öffentlich sein.

---

## 🎮 TKE.API

> Status: ✅ Stabil

Der **API-Layer** stellt die öffentliche Vertragsschicht der TKingEngine dar. Er definiert diejenigen Schnittstellen, die eine Anwendung, ein Spiel oder ein anderer externer Consumer benötigt, um mit der Engine zu interagieren.

`TKE.API` ersetzt den früheren `TKE.Abstraction`-Layer.

### Aktuelle Komponenten

* Öffentliche Engine-Interfaces
    
* Öffentliche Verträge für Engine-Module
    
* Öffentliche Abstraktionen für externe Anwendungen
    

Der Layer soll grundsätzlich keine konkrete Engine-Implementierung enthalten.

**Zentrale Fragestellung:**

> *„Welche Funktionen darf ein externer Consumer der Engine benutzen?“*

### Aktuelle Abhängigkeiten

* `TKE.Mathematics`
    

### Sichtbarkeit

`TKE.API` bildet die **öffentliche Grenze der Engine**.

Typen und Member sollen nur dann `public` sein, wenn sie tatsächlich Bestandteil des öffentlichen Engine-Vertrags sind.

> **Grundsatz:** `TKE.API` beschreibt das **Was**, nicht das **Wie**.

---

## 🖼️ TKE.Assets

> Status: 🔮 Zukunft

Der **Assets-Layer** übernimmt die Verwaltung und Verarbeitung sämtlicher Ressourcen der Engine.

Er stellt die Asset-Pipeline bereit und kapselt den Zugriff auf Ressourcen vom eigentlichen Engine-Core.

### Zukünftige Komponenten

* Texture Loader
    
* Model / Mesh Loader
    
* Shader Loader
    
* JSON Loader
    
* Asset Registry
    
* Asset Cache
    
* Asset Path Management
    

**Zentrale Fragestellung:**

> *„Woher kommen die Ressourcen der Anwendung?“*

### Aktuelle Abhängigkeiten

* `TKE.API`
    
* `TKE.Internal`
    

### Sichtbarkeit

Die Asset-Implementierung bleibt innerhalb der Engine gekapselt. Öffentliche Asset-Verträge werden bei Bedarf über `TKE.API` bereitgestellt.

> **Grundsatz:** Assets verwalten Ressourcen, sind jedoch nicht für die eigentliche Runtime-Orchestrierung verantwortlich.

---

## 📜 TKE.Composition

> Status: ✅ Stabil

Der **Composition-Layer** bildet die Vermittlungsschicht zwischen den verschiedenen Engine-Komponenten.

Er verbindet Module, Services und Runtime-Komponenten miteinander, ohne selbst die zentrale Engine-Runtime oder den Lifecycle zu kontrollieren.

### Aktuelle Komponenten

* **Module**
    
    * Module als zusammensetzbare Engine-Komponenten
        
* **Runtime**
    
    * Laufzeitumgebung für Module
        
* **Service**
    
    * Service-Resolver
        
    * Service-Wrapper
        
    * Komponentenbindung
        

**Zentrale Fragestellung:**

> *„Wie bringe ich verschiedene Engine-Komponenten zusammen?“*

### Aktuelle Abhängigkeiten

* `TKE.API`
    
* `TKE.Internal`
    

### Sichtbarkeit

Composition darf interne Engine-Verträge verwenden, stellt diese jedoch nicht automatisch als öffentliche API bereit.

> **Grundsatz:** Composition ist eine **Vermittlungsschicht (Mediator)**. Sie besitzt weder eine eigene zentrale Runtime noch einen permanenten globalen DI-Container oder Game-Logik.

---

## ⚙️ TKE.Core

> Status: ✅ Stabil

Der **Core-Layer** bildet die zentrale Runtime- und Ausführungslogik der Engine.

Er steuert die zeitlichen und logischen Abläufe der Engine und bildet damit das operative Zentrum zwischen Composition, Modulen und Root.

### Aktuelle Komponenten

* **Time**
    
* **Lifecycle**
    
* **Frame**
    
* **Loop**
    
* **Orchestrator**
    
* **Event**
    
    * Event Bus
        
* Runtime Context
    

**Zentrale Fragestellung:**

> _„Wie läuft die Engine?“_

Der Core verarbeitet die verschiedenen Runtime-Phasen und treibt die Engine-Cycles an.

Dazu gehören unter anderem:

* Initialisierung
    
* Frame Update
    
* Fixed Update
    
* Render Cycle
    
* Resize Events
    
* Shutdown
    

### Aktuelle Abhängigkeiten

* `TKE.API`
    
* `TKE.Composition`
    
* `TKE.Internal`
    

### InternalsVisibleTo

```text
TKE.Core
   └── InternalsVisibleTo → TKE.Root
```

Dadurch kann `TKE.Root` gezielt auf interne Core-Typen zugreifen, ohne diese Typen öffentlich machen zu müssen.

> **Grundsatz:** Core ist die **Steuerzentrale der Runtime**, nicht die öffentliche Engine-API.

---

## 📚 TKE.Documentation

> Status: ✅ Stabil

Der **Documentation-Layer** ist eine reine Dokumentationsschicht.

Er enthält keinen ausführbaren Source Code und keine Runtime-Komponenten.

### Aktuelle Komponenten

* Markdown-Dokumentation
    
* Architekturdefinitionen
    
* Systemdokumentation
    
* Designentscheidungen
    
* technische Referenzen
    

**Zentrale Fragestellung:**

> *„Wo kann ich Informationen über die Engine nachschlagen?“*

### Aktuelle Abhängigkeiten

Keine.

### Sichtbarkeit

Keine Runtime-Sichtbarkeit. Die Dokumentation beeinflusst weder Build noch Runtime.

> **Grundsatz:** Documentation beschreibt die Engine, ist aber kein Bestandteil ihrer Ausführung.

---

## 🖌️ TKE.Graphics (Erst ab Architecture 5.0)

> Status: 🔮 Zukunft

Der **Graphics-Layer** bildet das Rendering-System der TKingEngine.

Er abstrahiert native Grafik-APIs und stellt der Engine ein einheitliches Rendering-Modell zur Verfügung.

### Zukünftige Komponenten

* Graphics Device
    
* Rendering Context
    
* Command Submission
    
* Render Pipeline
    
* Buffers
    
* Textures
    
* Shaders
    
* Framebuffers
    
* Swapchain
    
* Vulkan Backend
    
* OpenGL Backend
    

**Zentrale Fragestellung:**

> *„Was stelle ich dar?“*

Graphics soll die Verbindung zwischen Engine-Rendering und der zugrunde liegenden GPU-API herstellen.

### Aktuelle Abhängigkeiten

Noch keine festgelegten ProjectReferences.

Geplante Abhängigkeiten:

* `TKE.Internal`
    
* `TKE.Mathematics`
    

### Geplante externe Abhängigkeiten

* Vulkan
    
* OpenGL
    
* DX12
    

> **Grundsatz:** Graphics kontrolliert die visuelle Ausgabe der Engine, während konkrete native API-Implementierungen hinter der Graphics-Abstraktion verborgen bleiben.

---

## 🔒 TKE.Internal

> Status: ✅ Stabil

Der **Internal-Layer** ist die geschlossene Vertragsschicht der TKingEngine.

Er ersetzt den internen Teil des früheren `TKE.Abstraction`-Layers.

Während `TKE.API` für externe Consumer bestimmt ist, stellt `TKE.Internal` Verträge bereit, die ausschließlich von ausgewählten Engine-Assemblies benötigt werden.

### Aktuelle Komponenten

* Interne Interfaces
    
* interne Engine-Verträge
    
* interne Systemkommunikation
    
* interne Erweiterungspunkte
    

Die konkreten Implementierungen verbleiben in den jeweils zuständigen Layern.

**Zentrale Fragestellung:**

> *„Welche Schnittstellen benötigt die Engine intern, ohne sie öffentlich machen zu müssen?“*

### Aktuelle Abhängigkeiten

Keine.

`TKE.Internal` besitzt bewusst keine ProjectReferences.

### InternalsVisibleTo

```text
TKE.Internal
   ├── InternalsVisibleTo → TKE.Modules
   ├── InternalsVisibleTo → TKE.Infrastructure
   └── InternalsVisibleTo → TKE.Root
```

Damit wird der Zugriff gezielt auf ausgewählte Engine-Assemblies beschränkt.

### Architekturprinzip

`TKE.Internal` ist **keine zweite Public API**.

Ein Interface gehört nur dann nach `TKE.Internal`, wenn es für die interne Zusammenarbeit der Engine notwendig ist und nicht Teil des öffentlichen Vertrags sein soll.

> **Grundsatz:** `TKE.Internal` beschreibt das interne **Was**, ohne die konkrete Implementierung des **Wie** vorzugeben.

---

## 🛠️ TKE.Infrastructure

> Status: ❌ Instabil (wegen Vulkan)

Der **Infrastructure-Layer** bildet die Übersetzungsschicht zwischen externen Bibliotheken und der Engine.

Er kapselt externe Wrapper und Plattformimplementierungen und verhindert, dass externe APIs direkt in Core oder anderen Engine-Schichten verwendet werden müssen.

### Aktuelle Komponenten

* Silk.NET Input
    
* Silk.NET Window
    
* Silk.NET Cursor
    
* zukünftiges Silk.NET Graphics / Vulkan
    

### Externe Abhängigkeiten

* `Silk.NET`
    
* `StbImageSharp`
    

### Aktuelle Engine-Abhängigkeiten

* `TKE.Internal`
    
* `TKE.Composition`
    

### InternalsVisibleTo

```text
TKE.Infrastructure
   └── InternalsVisibleTo → TKE.Root
```

Dadurch kann `TKE.Root` interne Infrastructure-Komponenten für das Bootstrapping verwenden.

**Zentrale Fragestellung:**

> *„Wie bekommt die Engine Zugriff auf externe Systeme?“*

> **Grundsatz:** Infrastructure ist die **Schutzmauer zwischen der Engine und externen Technologien**.

---

## 📐 TKE.Mathematics

> Status: ✅ Stabil

Der **Mathematics-Layer** stellt grundlegende mathematische Datentypen und Berechnungen für Engine und Anwendung bereit.

Er ist vollständig unabhängig von anderen TKingEngine-Layern.

### Aktuelle Komponenten

* **Mathematics**
    
    * **Vector - 2**
        
        * [[Vec2]]
            
        * [[Vec2F]]
            
        * [[Vec2I]]
            
    * **Vector - 3**
        
        * [[Vec3]]
            
        * [[Vec3F]]
            
        * [[Vec3I]]
            
    * **Vector - 4**  
        
        * [[Vec4]]
            
        * [[Vec4F]]
            
        * [[Vec4I]]
            
    * **Quaternion**
        
        * [[Quat]]
            
    * **Matrix - 4x4**
        
        * [[Mat4x4]] 
            
* **Geometry**
    
    * [[Plane]]
        
    * [[Frustum]]
        
    * [[Aabb]]
        
* **Intersections**
    
    * [[Ray]]
        

**Zentrale Fragestellung:**

> *„Welche mathematischen Operationen und Datentypen benötigt die Engine?“*

### Aktuelle Abhängigkeiten

Keine.

### Sichtbarkeit

Mathematics besitzt keine Abhängigkeiten auf andere TKingEngine-Layer und kann dadurch sowohl von Engine als auch Game unabhängig verwendet werden.

> **Grundsatz:** Mathematics ist eine **isolierte Basisschicht** und darf nicht von höheren Engine-Layern abhängig werden.

---

## 🧩 TKE.Modules

> Status: ✅ Stabil

Der **Module-Layer** enthält die eigentlichen funktionalen Features der Engine.

Das modulare Konzept ermöglicht die Erweiterung der Engine, ohne den grundlegenden Runtime-Aufbau verändern zu müssen.

### Aktuelle Komponenten

* #Window
    
* #Cursor
    
* #Input
    
* #Renderer
    


Jedes Modul besitzt die für seine Funktion benötigte interne Verwaltung und kommuniziert über definierte Engine-Verträge mit den übrigen Schichten.

**Zentrale Fragestellung:**

> _„Welche Features stellt die Engine bereit?“_

### Aktuelle Abhängigkeiten

- `TKE.API`
    
- `TKE.Internal`
    

### InternalsVisibleTo

```text
TKE.Modules
   └── InternalsVisibleTo → TKE.Root
```

Dadurch kann der Root-Layer interne Module für die Runtime zusammensetzen und konfigurieren.

> **Grundsatz:** Modules enthalten die **konkreten Engine-Features**, nicht deren zentrale Orchestrierung.

---

## TKE.Root

## 🚀 TKE.Root

> Status: ✅ Stabil

Der **Root-Layer** ist der Composition Root der TKingEngine und fungiert als zentraler Einstiegspunkt für die Engine-Runtime.

Er führt die verschiedenen Engine-Schichten zusammen und stellt den kontrollierten Übergang zwischen Engine und Anwendung her.

### Aktuelle Komponenten

- **Engine**
    
    - `TKingEngine`
        
- **Bootstrap**
    
    - `EngineBootstrap`
        
- Runtime-Zusammenstellung
    
- Zusammensetzung der Module
    
- Initialisierung der Infrastruktur
    

**Zentrale Fragestellung:**

> _„Wie wird aus den einzelnen Engine-Komponenten eine laufende Engine?“_

Der Root-Layer besitzt Kenntnis über die benötigten Engine-Schichten und führt diese während des Bootstrappings zusammen.

### Aktuelle Abhängigkeiten

- [[Engine Schichtensystem#🎮 TKE.API|TKE.API]]
    
- [[Engine Schichtensystem#🖼️ TKE.Assets|TKE.Assets]]
    
- [[Engine Schichtensystem#📜 TKE.Composition|TKE.Composition]]
    
- [[Engine Schichtensystem#⚙️ TKE.Core|TKE.Core]]
    
- [[Engine Schichtensystem#🛠️ TKE.Infrastructure|TKE.Infrastructure]]
    
- [[Engine Schichtensystem#🔒 TKE.Internal|TKE.Internal]]
    
- [[Engine Schichtensystem#📐 TKE.Mathematics|TKE.Mathematics]]
    
- [[Engine Schichtensystem#🧩 TKE.Modules|TKE.Modules]]
    

### Architekturprinzip

`TKE.Root` ist der Ort, an dem die Engine **zusammengesetzt**, nicht grundsätzlich implementiert wird.

Interne Komponenten wie `EngineLoop` bleiben dabei intern.

Beispiel:

```csharp
public sealed class TKingEngine
{
    private readonly EngineLoop loop;

    internal TKingEngine(EngineLoop loop)
    {
        this.loop = loop;
    }

    public void Run() => loop.Run();
}
```

Der externe Consumer sieht somit:

```text
TKingEngine
   └── Run()
```

aber nicht:

```text
EngineLoop
EngineContext
Lifecycle Internals
interne Module
interne Services
```

> **Grundsatz:** Root ist der **Zünder und Composition Root der Engine**. Er macht interne Komponenten nutzbar, ohne sie selbst zur Public API zu machen.

---

# Abhängigkeitsdiagramm

```mermaid
graph TD

    classDef app fill:#6a1b9a,stroke:#4a148c,stroke-width:3px,color:#fff;
    classDef stable fill:#2e7d32,stroke:#1b5e20,stroke-width:2px,color:#fff;
    classDef unstable fill:#c62828,stroke:#8e0000,stroke-width:2px,color:#fff;
    classDef future fill:#1565c0,stroke:#0d47a1,stroke-width:2px,color:#fff;
    classDef internal fill:#455a64,stroke:#263238,stroke-width:2px,color:#fff;
    classDef isolated fill:#546e7a,stroke:#37474f,stroke-width:2px,color:#fff;
    classDef documentation fill:#795548,stroke:#4e342e,stroke-width:2px,color:#fff;
    classDef external fill:#37474f,stroke:#263238,stroke-width:2px,color:#fff;

    subgraph Legend["Legende"]
        P["→ ProjectReference"]:::stable
        I["-.-> InternalsVisibleTo"]:::internal
        F["🔮 Zukunft"]:::future
    end

    CyA["🎮 CyA<br/>Game / Host"]:::app

    API["🎮 TKE.API<br/>Public Contract"]:::stable
    Assets["🖼️ TKE.Assets"]:::future
    Composition["📜 TKE.Composition"]:::stable
    Core["⚙️ TKE.Core"]:::stable
    Documentation["📚 TKE.Documentation"]:::documentation
    Graphics["🖌️ TKE.Graphics"]:::future
    Internal["🔒 TKE.Internal"]:::internal
    Infrastructure["🛠️ TKE.Infrastructure"]:::unstable
    Mathematics["📐 TKE.Mathematics"]:::isolated
    Modules["🧩 TKE.Modules"]:::stable
    Root["🚀 TKE.Root"]:::stable

    SilkNet["Silk.NET"]:::external
    Stb["StbImageSharp"]:::external

    %% Application
    CyA --> API
    CyA --> Root

    %% API
    API --> Mathematics

    %% Assets
    Assets --> API
    Assets --> Internal

    %% Composition
    Composition --> API
    Composition --> Internal

    %% Core
    Core --> API
    Core --> Composition
    Core --> Internal

    %% Infrastructure
    Infrastructure --> Internal
    Infrastructure --> SilkNet
    Infrastructure --> Stb

    %% Modules
    Modules --> API
    Modules --> Internal

    %% Root
    Root --> API
    Root --> Assets
    Root --> Composition
    Root --> Core
    Root --> Infrastructure
    Root --> Internal
    Root --> Mathematics
    Root --> Modules

    %% Graphics - future architecture
    Graphics -.-> Internal
    Graphics -.-> Mathematics

    %% InternalsVisibleTo
    Internal -.->|InternalsVisibleTo| Modules
    Internal -.->|InternalsVisibleTo| Infrastructure
    Internal -.->|InternalsVisibleTo| Root

    Core -.->|InternalsVisibleTo| Root
    Infrastructure -.->|InternalsVisibleTo| Root
    Modules -.->|InternalsVisibleTo| Root

    %% Documentation intentionally isolated
    Documentation
```

---

### Ein wichtiger Architekturpunkt für die nächste Runde

Ich habe bei `TKE.Graphics` **bewusst noch keine echte `ProjectReference` eingetragen**, weil du gesagt hast, dass es momentan nur als zukünftiger Layer existieren soll. Deshalb sind die dort eingezeichneten Verbindungen **gestrichelt**.

Ebenso habe ich `InternalsVisibleTo` **nicht als normale Abhängigkeit dargestellt**. Das ist wichtig: Eine `ProjectReference` sagt _„Diese Assembly benötigt diese Assembly“_, während `InternalsVisibleTo` sagt _„Diese Assembly darf zusätzlich auf meine `internal`-Typen zugreifen.“_

Damit hast du jetzt eine Dokumentation, die deine neue **API/Internal-Architektur tatsächlich widerspiegelt**, statt noch die alte `TKE.Abstraction`-Struktur zu beschreiben.