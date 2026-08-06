---
Datum: 02.08.2026
Siehe auch:
tags:
  - Engine
  - Architecture
  - Interior
  - Layer
---
# Layers



---

## 🧱 TKE.Abstraction (veraltet)

> Status: ✅ Stabil, jedoch veraltetes Konzept

Der `#Abstraction`-Layer enthält ausschließlich Verträge, Datenstrukturen und Konfigurationen – jedoch keinerlei Logik, Abhängigkeiten oder konkrete Klassen.

Aktuelle **Komponenten**:

* `Interfaces`
    
* `Structs`
    
* `Enums`
      

**Zentrale Fragestellung:** "*Was sollte das überhaupt beinhalten?*"

Aktuelle **Abhängigkeiten**:

* #Mathematics
      

Die Abstraktionsschicht definiert visionsartig, welche Konzepte und Bausteine die Engine grundsätzlich umfasst. Sie besitzt aktuell keine Abhängigkeiten und soll auch künftig vollständig isoliert bleiben.

> **Grundsatz:** **Abstraktionen** dürfen von keiner anderen Engine-Schicht wissen. Sie bildet das Fundament, auf dem alle übrigen Schichten aufbauen.

---

## 🎮 TKE.API (Architecture 4.0)

> Status: 🔮 Zukunft

Der #API -Engine-Layer fungiert als öffentlicher Zugang zu den gesammelten Features der Module und der Engine. Ab dieser Schicht beginnt die Kopplung zwischen der Engine und dem eigentlichen Spiel.

Aktuelle **Komponenten**:

* Derzeit keine implementationsseitigen Inhalten – dient aktuell als Ordnungskonzept zur Restrukturierung des veralteten #Abstraction -Layers.
  
**Zentrale Fragestellung:** "*Wo bekomme ich die Nutzungs-Features der Engine?*"

Aktuelle **Abhängigkeiten**:

* Zukunft
      

Sie stellt den zentralen Schlüssel zur Verwendung der Engine-Module dar und macht die Engine für die Anwendung überhaupt erst nutzbar. Die Schicht weist aktuell keine Abhängigkeiten auf.

> **Grundsatz:** Die **API**-Schicht beinhaltet ausschließlich Interfaces (keine Klassen), um eine strikte Neutralität zwischen Engine und Spiel zu gewährleisten. Die Engine muss somit nicht wissen, was das Spiel tut, sondern führt lediglich dessen Vorgaben aus.

---

## 🖼️ TKE.Assets

> Status: 🔮 Zukunft

Der #Assets -Layer übernimmt die Steuerung und Verwaltung sämtlicher Engine-Ressourcen. Er kontrolliert Asset-Pfade, Asset-Caching sowie die gesamte Asset-Pipeline.

### Unterstützte Formate (Loaders):

* **Texture**
    
* **Models** (Mesh-Dateien)
    
* **Shader**
      
* **JSON** (und vergleichbare Formate)
    

**Zentrale Fragestellung:** "*Woher kommen die Ressourcen der Anwendung?*"

Diese Schicht repräsentiert das visuelle Erscheinungsbild der Engine. Da die Integration noch bevorsteht, existieren aktuell keine Abhängigkeiten.

Aktuelle **Abhängigkeiten**:

* Zukunft
      

> **Grundsatz:** Assets stellen sowohl für das Spiel als auch für die Engine die speicherintensivsten Elemente dar, sind jedoch zeitgleich essenzielle Komponenten der Anwendung.

---

## 📜 TKE.Composition

> Status: ✅ Stabil

Der #Composition -Layer ermöglicht ein komponentenbasiertes Design innerhalb der Engine. Er stellt sowohl konkrete Klassen als auch Verträge zur gemeinsamen Nutzung bereit und definiert die Verbindungsglieder zwischen [[EngineLayers#TKE.Root|TKE.Root]] und den übrigen Engine-Schichten.

Aktuelle **Komponenten**:

* #Module - *Das Module selbst als Komponente.*
    
* #Runtime - Laufzeitumgebung für die Module
    
* #Service - Service-Infrastruktur für Resolver und verschiedene Wrapper-Typen
    

**Zentrale Fragestellung:** "*Wie bringe ich verschiedene Komponenten der Engine zusammen?*"

Als zentraler Komponenten-Hub sorgt diese Schicht für eine geordnete, saubere und konsistente Bindung zwischen den einzelnen Funktionsbereichen und Layern.

Aktuelle **Abhängigkeiten**:

* #Abstraction (ab Arch. 4.0, #Internal)
    

> **Grundsatz:** Composition ist eine reines Vermittlungsschicht (_Mediator_). Sie beinhaltet weder eine eigene Runtime bzw. Lifecycle-Steuerung noch permanente DI-Container oder Game-Logik.

---

## ⚙️ TKE.Core

> Status: ✅ Stabil

Der #Core -Layer bildet das Herzstück und das Gehirn der #Engine. 

Aktuelle **Komponenten**:

* #Time
    
* #Lifecycle
    
* #FrameCycle
    
* #Loop
    
* #Orchestrator *(für die Modules)*
    
* #Event - *Bus*
    

Zentrale Fragestellung: "*Wie läuft die Engine eigentlich?*".

Er steuert und treibt die zentralen Ausführungszyklen ( #Cycle ) der Engine für die unterschiedlichen Einsatzzwecke an.

Aktuelle **Abhängigkeiten**:

* #Abstraction (ab Arch. 4.0, #Internal)
    
* #Composition 
      

> **Grundsatz:** Der Core ist die Steuerzentrale – er treibt die Engine-Cycles über verschiedene Nutzungsszenarien hinweg an.

---

## TKE.Documentation (Architecture 4.0)

> Status: ✅ Stabil

Der Layer #Documentation -Layer ist eine reine Dokumentationsschicht. Es gibt kein Source Code bzw. kein Funktionscode. 

Aktuelle **Komponenten**:

* Aufgrund das es eine reine Dokumentationsschicht ist, braucht es keine Komponenten.
    

**Zentrale Fragestellung:** "*Wo kann ich nach Informationen nachgucken*"

Es ist für Entwickler und LLMs, um Grundlegende Informationen der Engine Systeme nachzugucken.

Aktuelle **Abhängigkeiten**:

*   Aufgrund das es eine reine Dokumentationsschicht ist, braucht es keine Abhängigkeiten.
      

 > **Grundsatz:** Dokumentationen ist eine in Format Markdown Dokumentation der Engine für wichtige Informationen, Existenz und Design der Engine.

---

## TKE.Graphics (Architecture 5.0)

> Status: 🔮 Zukunft

Der Layer #Graphics -Layer ist das Kernstück für jegliche visuelle Darstellung. Seine Aufgabe ist es, native GPU-APIs in eine vereinfachte, modulare Engine-Graphics-API zu übersetzen.

Aktuelle **Komponenten**:

* Derzeit keine **Komponenten** vorhanden.
    

**Zentrale Fragestellung:** "*Was stelle ich da?*"

Er bindet die GPU an die Engine an, um ein performantes, aber gleichzeitig zugängliches und modulares Render-System bereitzustellen. Aktuell bestehen keine Abhängigkeiten.

Aktuelle **Abhängigkeiten**:

* Zukunft
      

> **Grundsatz:** Graphics ist das Rendering-System der Engine – es kontrolliert die komplette visuelle Ausgabe der Anwendung.

---

## TKE.Internal (Architecture 4.0)

> Status: 🔮 Zukunft

Der #Internal -Layer ist die geschlossene Schnittstelle innerhalb der Engine. Im Gegensatz zur öffentlichen [[EngineLayers#🎮 TKE.API (Architecture 4.0)|TKE.API]] ist dieser Bereich für die Außenwelt (Spieleentwickler, Modder) unsichtbar und regelt die untergeordneten, internen Engine-Schnittstellen.

Aktuelle **Komponenten**:

* Derzeit keine **Komponenten** vorhanden.
    

**Zentrale Fragestellung:** "*Wo sind die Engine relevanten Schnittstellen?*"

Er stellt eine gekapselte API bereit, die vor dem Zugriff durch Spiele-Designer oder Modder geschützt ist. Es bestehen aktuell keine Abhängigkeiten (soll auch künftig frei von externen Abhängigkeiten bleiben).

Aktuelle **Abhängigkeiten**:

* Zukunft
      

> **Grundsatz:** Internal ist das gerüstbildende Bindeglied für systeminterne Prozesse der Engine.

---

## TKE.Infrastructure

Der #Infrastructure -Layer dient als Übersetzer zwischen externen Wrappern und der Engine. Er beinhaltet ein Resolver-System mit Anbindung an die #Service -Struktur. Über Konfigurationen und Settings wird so eine vollständige API-Unabhängigkeit garantiert.

Aktuelle **Komponenten**:

* #SilkNet - für #Input
      
* #SilkNet - für #Window
    
* #SilkNet - für #Cursor
    
* #SilkNet - für #Graphics (Vulkan)
    

Zentrale Fragestellung: "*Wie bekommt die Engine, ihre Inputs?*"

Diese Schicht bildet das direkte Interface zur Außenwelt und agiert als schützende Schutzmauer (`Wall`) für die Engine.

Aktuelle **Abhängigkeiten**:

* **Wrapper**
      
    * #SilkNet
          
    * `StbImageSharp`
          
* Engine
      
    * #Abstraction
          

> **Grundsatz:** Die Infrastruktur ist die dedizierte Übersetzungsschicht zwischen der Engine und Drittanbieter-Wrappern.

---

## TKE.Mathematics

> Status: ✅ Stabil

Der #Mathematics -Layer bietet mathematische Berechnungen und Datentypen, die sowohl von der Engine als auch vom Spiel völlig unabhängig genutzt werden können.

Aktuelle **Komponenten**:

* **Mathematics**
      
    * [[Vec2]], [[Vec2F]], [[Vec2I]],  (Vector2)
          
    * [[Vec3]], [[Vec3F]], [[Vec3I]], (Vector3)
          
    * [[Vec4]], [[Vec4F]], [[Vec4I]], (Vector4)
          
    * [[Quat]] (Quaternion)
          
    * [[Mat4x4]] (Matrix4x4)
          
* **Geometry**
      
    * [[Plane]]
          
    * [[Frustum]]
          
    * [[Aabb]]
          
* **Intersections**
      
    * [[Ray]] (`Raycast`)
          

Zentrale Fragestellung: "*Welche Umrechnungen nutze ich?*".

Aktuelle **Abhängigkeiten**:

* Es hat keine Abhängigkeiten
      

Um sich nicht von externen Wrappern oder dem zugrundeliegenden System abhängig zu machen, stellt die Engine ihre eigene mathematische Bibliothek bereit. Es bestehen keine Abhängigkeiten (soll auch künftig frei von Abhängigkeiten bleiben).

> **Grundsatz:** Mathematics dient als zentrale mathematische Schnittstelle für vielfältige Anwendungsfälle innerhalb der Engine.

---

## TKE.Module

> Status: ✅ Stabil

Der #Module -Layer enthält die eigentlichen Features der Engine. Das modulare Konzept erlaubt eine stetige Erweiterung der Engine, ohne dass das grundlegende Architekturdesign angepasst werden muss.

Aktuelle **Komponenten**:

* #Window
    
* #Cursor
    
* #Input
    
* #Renderer
    

Zentrale Fragestellung: "*Was sind die Features der Engine*".

Jedes Modul besitzt einen eigenen Manager, der die internen Zustände verwaltet, Laufzeit-Ereignisse verarbeitet und Daten an die jeweilige Modul-Klasse weiterleitet.

Aktuelle Abhängigkeiten:

* #Abstraction (ab Arch. 4.0, #Internal)
    

> **Grundsatz:** Der Module-Layer beherbergt den Quellcode der einzelnen Features, der für die konkreten Berechnungen notwendig ist.

---

## TKE.Root

Der #Root -Layer ist der Zusammenschluss aller Schichten und fungiert als "Zünder" der Engine. Er bringt sämtliche Komponenten zusammen, um ein geordnetes Hochfahren (_Bootstrapping_) zu garantieren.

Aktuelle Komponenten:

* #Module für die Runtime (nicht der eigentliche Source-Code)
    
    * #Window
        
    * #Cursor
        
    * #Input
        
    * #Renderer
        
* #Bootstrapper
    
* #TKingEngine (Main / Der Zünder)
    

Zentrale Fragestellung: "*Wie kommt alles zusammen?*".

In der Methode des `EngineBootstrapper` laufen alle Module der Engine zusammen.

Aktuelle Abhängigkeiten:

* #Abstraction
    
* #Composition
    
* #Core
    
* #Module
    
* #Infrastructure 
    

---
## Abhängigkeitdiagramm

```mermaid
graph TD
    classDef stable fill:#2e7d32,stroke:#1b5e20,stroke-width:2px,color:#fff;
    classDef future fill:#1565c0,stroke:#0d47a1,stroke-width:2px,color:#fff;
    classDef defaultLayer fill:#37474f,stroke:#263238,stroke-width:2px,color:#fff;

    subgraph Legende
        L1[✅ Stabil]:::stable
        L2[🔮 Zukunft]:::future
        L3[Standard]:::defaultLayer
    end

    %% Layer
    Root["🚀 TKE.Root"]:::defaultLayer
    Module["🧩 TKE.Module"]:::stable
    Core["⚙️ TKE.Core"]:::stable
    Composition["📜 TKE.Composition"]:::stable
    Infrastructure["🛠️ TKE.Infrastructure"]:::defaultLayer

    API["🎮 TKE.API"]:::future
    Internal["🔒 TKE.Internal"]:::future
    Graphics["🖌️ TKE.Graphics"]:::future
    Assets["🖼️ TKE.Assets"]:::future

    Abstraction["🧱 TKE.Abstraction"]:::stable
    Mathematics["📐 TKE.Mathematics"]:::stable

    SilkNet["Silk.NET"]
    Stb["StbImageSharp"]

    %% Root
    Root --> Module
    Root --> Core
    Root --> Composition
    Root --> Infrastructure
    Root --> Abstraction

    %% Module
    Module --> Internal

    %% Core
    Core --> Composition
    Core --> Internal

    %% Composition
    Composition --> Internal

    %% Infrastructure
    Infrastructure --> Abstraction
    Infrastructure --> SilkNet
    Infrastructure --> Stb

    %% Abstraction
    Abstraction --> Mathematics

    %% Zukunft
    API --> Module
    API --> Core
    API --> Graphics
    API --> Assets

    Graphics --> Internal
    Graphics --> Mathematics

    Assets --> Mathematics

    %% Isolierte Basisschicht
    Mathematics
```

---
