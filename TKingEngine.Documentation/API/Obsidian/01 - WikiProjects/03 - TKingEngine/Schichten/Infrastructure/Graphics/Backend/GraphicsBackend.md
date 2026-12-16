---
Datum: 31.07.2026
Status: Legacy
Architektur: 4.x
Ersetzt durch: "[[Graphics Layer (WIP)]]"
Siehe auch:
Tags:
  - Documentation
  - Infrastructure
  - Graphics
  - Backend
  - Resolver
---

> [!warning] Legacy Architecture 4.x
> Dieses Dokument beschreibt das entfernte `TKingEngine.Infrastructure.Graphics`-Resolver-System. Fuer den aktiven Architecture-5.0-Stand gilt [[Graphics Layer (WIP)]].

# 🛠️ Graphics-Backend-Auflösungssystem (Graphics Backend Layer)

Die Dokumentation beschreibt die Zusammenstellung und Auflösung von Grafik-Backends innerhalb der `TKingEngine.Infrastructure.Graphics.Backend`-Infrastruktur sowie der zugehörigen Abstraktionen.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure / Abstractions`
    
* **Namespace**: 
    
    * **Schnittstellen**: `TKingEngine.Abstractions.Infrastructure.Graphics.Backend`
        
    * **Implementierungen**: `TKingEngine.Infrastructure.Graphics.Backend`
        

### ❓ Warum existiert diese Klasse?

Das System aus `GraphicsBackendContext`, `GraphicsBackendResolver` und `GraphicsBackendServices` existiert, um eine Entkopplung zwischen abstrakten Grafik-Einstellungen (`GraphicsBackendSettings`) und der konkreten Erzeugung spezifischer Render-Backends (wie `VulkanBackend`) zu schaffen. 

Es kapselt Laufzeit-Abhängigkeiten, die erst nach der Initialisierung des Fenstersystems verfügbar sind.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IGraphicsBackendResolver` – *Vertrag zur Auflösung konkreter `IRendererBackend`-Instanzen basierend auf Einstellungen.*
        
    * `IGraphicsBackendServices` – *Service-Vertrag zur Erzeugung von `IGraphicsBackendResolver`-Instanzen.*
        
    * `INativeWindowHandle` – *Abstraktion für den Zugriff auf native Fenster-Handles.*
        
    * `IEventBus` – *Zentraler Event-Bus der Engine.*
        
    * `IRendererBackend` – *Ziel-Schnittstelle für instanziierte Grafik-Backends.*
        
* **Klasseneigenschaften**:
    
    * `GraphicsBackendContext` (`sealed`) – *Reine Datenklasse / Container für Laufzeit-Abhängigkeiten.*
        
    * `GraphicsBackendResolver` (`sealed`, implementiert `IGraphicsBackendResolver`) – *Konkreter Resolver zur Auswertung von Einstellungen.*
        
    * `GraphicsBackendServices` (`sealed`, implementiert `IGraphicsBackendServices`) – *Factory-Service zur Verkapselung der Context- und Resolver-Erstellung.*
        

#### **Schnittstellen-Dokumentationen**

##### `IGraphicsBackendResolver`

* `IRendererBackend Resolve(GraphicsBackendSettings settings)`: Löst eine konkrete Backend-Instanz basierend auf den übergebenen Einstellungen auf.

##### `IRendererBackendServices`

* `IRendererBackendResolver CreateResolver(INativeWindowHandle windowHandleProvider, IEventBus eventBusProvider, ILogger logger)`: Erstellt eine einsatzbereite Resolver-Instanz inklusive neuem Kontext.

### ❓ Warum wurde diese Architektur entschieden?

* **Entkopplung:** Höhere Ebenen arbeiten nur mit `GraphicsBackendSettings` und `IRendererBackendResolver`, ohne konkrete Typen wie `VulkanBackend` zu kennen.
    
* **Deferred Dependency Usage:** Laufzeit-Abhängigkeiten werden nach Abschluss der Engine-Komposition gesammelt und erst bei der Backend-Erzeugung verwendet.
    
* **Erweiterbarkeit:** Neue Render-Backends (z. B. OpenGL) können im Pattern-Matching des Resolvers ergänzt werden, ohne die abrufenden Services zu ändern.
    

### ❓ Fehlerverhalten?

* **`RendererBackendResolver.Resolve`**: Da keine Zuordnung zwischen den übergebenen `GraphicsBackendSettings` und einem unterstützten `IRendererBackend` existiert.
    
* **Exception:** Es wird eine `NotSupportedException` protokolliert und geworfen, da kein passender Backend-Factory-Fall für die Konfiguration hinterlegt ist.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

1. **`RendererBackendServices`** wird mit `CreateResolver(...)` aufgerufen und erzeugt eine Instanz von `RendererBackendContext` mit den übergebenen Abstraktionen (`INativeWindowHandle`, `IEventBus`).
    
2. **`RendererBackendServices`** instanziiert den `RendererBackendResolver` und übergibt ihm den erzeugten `RendererBackendContext`.
    
3. Aufruf von **`RendererBackendResolver.Resolve(settings)`**: Der Resolver prüft den Laufzeittyp der Einstellungen mittels Pattern Matching (z. B. `VulkanSettings`).
    
4. Bei Übereinstimmung wird das entsprechende Backend (z. B. `VulkanBackend`) erzeugt und mit den im `RendererBackendContext` hinterlegten Abhängigkeiten versorgt.
    

### ❓ Welche Prozesse führt sie aus?

* **Kompilierung des Ausführungskontextes:** `RendererBackendServices` bündelt `INativeWindowHandle` und `IEventBus` in einen `RendererBackendContext`.
    
* **Backend-Auswahl anhand des Einstellungstyps:** `RendererBackendResolver` wertet den Typ von `GraphicsBackendSettings` aus.
    
* **Instanziierung:** Erzeugung konkreter Backends (`VulkanBackend`) unter Weitergabe der Kontext-Abhängigkeiten.
    
* **Was darf sie nicht tätigen?**: Das System darf keine internen Render-Loops ausführen oder direkte Grafik-Befehle an die GPU senden.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt reine Erzeugungs- und Auflösungsdienste für die Initialisierungsphase der Engine bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung gemeinsam benötigter Laufzeit-Abhängigkeiten von Laufzeithandles für die spätere Backend-Erzeugung (`RendererBackendContext`).
        
    * Zuordnung von `GraphicsBackendSettings` zum korrekten `IRendererBackend` (`RendererBackendResolver`).
        
    * Kapselung des Zusammenbaus von Kontext und Resolver (`RendererBackendServices`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Validierung oder Ausführung von Rendering-Befehlen.
        
    * Die Erzeugung der nativen Fensterinstanz selbst (erhält nur das `INativeWindowHandle`).
        
    * Die Verwaltung des Haupt-Engine-Loops.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `INativeWindowHandle windowHandleProvider`
        
    * `IEventBus eventBusProvider`
        
    * `GraphicsBackendSettings settings`
        
* **Output**:
    
    * `IRendererBackendResolver` (aus `RendererBackendServices`)
        
    * `IRendererBackend` (aus `RendererBackendResolver`)
        
* **Datenfluss**: Abhängigkeiten fließen über den Factory-Service in den `RendererBackendContext`. Bei Aufruf von `Resolve` fließen die Einstellungen hinein, und ein betriebsbereites `IRendererBackend` fließt als Ergebnis heraus.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Für die einmalige Engine-Komposition vorgesehen. Es bestehen keine speziellen Synchronisationsmechanismen, da die Erstellung typischerweise auf einem einzelnen Thread erfolgt.
    

### ❓ Hat es besondere Performance Regeln?

* Nicht relevant. Die Erzeugung erfolgt als Einmalaufruf während der Startphase der Engine.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `INativeWindowHandle` und `IEventBus` müssen vor Aufruf von `CreateResolver` bzw. `VulkanBackend.Initialize()` vollständig initialisiert vorliegen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Wenn `Resolve` erfolgreich zurückkehrt, ist das zurückgegebene `IRendererBackend` vollständig konstruiert und mit allen notwendigen Laufzeithandles versorgt.
    

---

## 🩷 Cycle

* Nicht relevant. Die Klassen nehmen nicht direkt an den wiederkehrenden Orchestrator- oder Lifecycle-Phasen (Tick/Render) teil, sondern werden einmalig während der Setup-/Aktivierungsphase aufgerufen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```
GraphicsBackendSettings -> RendererBackendResolver -> VulkanBackend
RendererBackendResolver <- RendererBackendContext
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Services[RendererBackendServices] .->|implementiert| IServices[IRendererBackendServices]
    Services -->|erzeugt| Context[RendererBackendContext]
    Services -->|erzeugt| Resolver[RendererBackendResolver]
    
    Resolver .->|implementiert| IResolver[IRendererBackendResolver]
    Resolver -->|liest| Context
    
    Context -->|speichert| WindowHandle[INativeWindowHandle]
    Context -->|speichert| EventBus[IEventBus]
    
    Resolver -->|Resolve settings| Vulkan[VulkanBackend]
    Vulkan ==>|Abstraktion| Backend[IRendererBackend]
```

* **Interfaces**:
    
    * `IRendererBackendServices`
        
    * `IRendererBackendResolver`
        
    * `IRendererBackend`
        
    * `INativeWindowHandle`
        
    * `IEventBus`
        
* **Klassen**:
    
    * `RendererBackendServices`
        
    * `RendererBackendResolver`
        
    * `RendererBackendContext`
        
    * `VulkanBackend`
        
    * `GraphicsBackendSettings` / `VulkanSettings`
        

---
