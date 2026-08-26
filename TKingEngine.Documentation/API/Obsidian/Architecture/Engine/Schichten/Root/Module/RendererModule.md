---
Datum: 27.07.2026
Siehe auch:
  - "[[CursorModule]]"
  - "[[InputModule]]"
  - "[[WindowModule]]"
  - "[[RuntimeRegistry]]"
Tags:
  - Documentation
  - Root
  - Module
  - Renderer
  - TKE
---

# 🖥️ RendererModule (TKingEngine.Root.Engine.Modules)

Das `RendererModule` fungiert als reine Orchestrierungsschicht innerhalb der Engine-Architektur. Es verwaltet den Lebenszyklus des **Render-Subsystems**, löst das Grafik-Backend auf und verdrahtet die Komponenten der Per-Frame-Render-Pipeline.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Root / Engine / Modules`
    
* **Namespace**: `TKingEngine.Root.Engine.Modules`
        
    * **Klasse**: `RendererModule`
        
    * **Implementierung**: Implementiert alle Kern-Lifecycle-Interfaces (`IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IDisposableModule`).
        

### ❓ Warum existiert diese Klasse?

Das `RendererModule` wurde geschaffen, um das Rendering-Subsystem vollständig entkoppelt und datengetrieben über die Engine-Konfiguration (`EngineConfig.Graphics`) einzubinden. Es vermeidet direkte Abhängigkeiten zu konkreten Grafik-APIs (wie Vulkan, Direct3D oder OpenGL) und verbindet das native Fenster-Handle aus dem `WindowModule` mit dem Grafik-Backend.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * Implizit gebunden an die Lifecycle-Interfaces des `Composition`-Frameworks.
        
* **Klasseneigenschaften**:
    
    * `internal class RendererModule`
        
* **Direkte Beziehungen**:
        
    * `ILogger` – *Wird zur Diagnose und Protokollierung der Modul-Phasen verwendet.*
        
    * `IEventBus` – *Globaler Event-Bus für die Bereitstellung an den Backend-Resolver.*
        
    * `ITime`, `IFixedTime`, `IFrameTime` – *Zeitmessungs-Dienste zur Erstellung des `EngineFrameCycle`.*
        
    * `WindowModule` – *Liefert das native Fenster-Handle für das Swapchain-Binding.*
        
    * `IRendererBackendServices` & `IRendererBackendResolver` – *Wird während Activate erzeugt und ausschließlich zur Backend-Auflösung verwendet.*
        
    * `IRendererBackend` – *Konkretes Grafik-Backend.*
        
    * `RenderManager` – *Haupt-Controller für Rendering und Per-Frame-Ausführung.*
        
    * `IRuntimeRegistry` – *Registrierungsstelle für die Einbindung des `RenderManager` in die Engine-Schleife.*
        

### ❓ Warum wurde diese Architektur entschieden?

Die Trennung zwischen Resolver, Backend und Manager ermöglicht ein flexibles Auswechseln der Rendering-API zur Laufzeit oder per Konfiguration.

* **Gründe für das Design:**
    
    * **Späte GPU-Allokation:** Das Grafik-Backend wird erst in der Phase `Activate()` aufgelöst und initialisiert, nachdem das native Fenster im `WindowModule` bereitsteht.
        
    * **API-Agnostisch:** Das Modul kennt keine low-level Render-Befehle oder API-Spezifika.
        
    * **Kompakte Loop-Einbindung:** Über `Runtime()` wird der `RenderManager` direkt als initialisierbar und als Render-Target in die zentrale Ausführungsschleife eingetragen.
        

### ❓ Fehlerverhalten?

* `Validate()`: Wirft eine `ArgumentNullException`, wenn die Abhängigkeit zum `WindowModule` in der Phase `Wire()` nicht aufgelöst werden konnte.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Das Modul wird vom `EngineOrchestrator` durch die phasenbasierten Lifecycle-Methoden aufgerufen. In `Wire()` sammelt es die benötigten Dienste, in `Activate()` baut es das Grafik-Backend auf und in `Runtime()` registriert es den Render-Ablauf im System.

### ❓ Welche Prozesse führt sie aus?

1. **Wire:** Bezieht das `WindowModule` aus dem `IModuleContext` sowie `IRendererBackendServices` aus den `IModuleServices`.
    
2. **Validate:** Prüft das `WindowModule` auf `null`.
    
3. **Activate:** Erstellt mit dem nativen Handle des `WindowModule` einen Backend-Resolver, löst das `IRendererBackend` über `EngineConfig.Graphics` auf, instanziiert `EngineFrameCycle` und baut den `RenderManager` auf.
    
4. **Runtime:** Registriert den `RenderManager` über `IRuntimeRegistry` sowohl als `Initializable` als auch für den `Render`-Schritt.
    
5. **Dispose:** Ruft `Dispose()` am `RenderManager` auf und setzt alle Referenzen auf `null`.
    
* **Was darf sie nicht tätigen?**:
        
    * Darf in der Phase `Wire()` **keine** GPU-Ressourcen allokieren oder auf das native Fenster-Handle zugreifen.
        
    * Darf **keine** spezifischen Grafik-API-Typen (z. B. Vulkan/OpenGL-Handles) direkt referenzieren.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie bereitet die gesamte Grafikinfrastruktur für die Engine vor und bindet sie in den zentralen Loop ein.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich for**:
    
    * Die phasenreine Orchestrierung des Render-Subsystems.
        
    * Die Verknüpfung von Time-Services, Window-Handle und Grafik-Backend.
        
    * Die Registrierung der Render-Pipeline im `IRuntimeRegistry`.
        
* **Ausdrücklich nicht verantwortlich for**:
        
    * Die direkte Erzeugung von Zeichenbefehlen oder Pipeline-State-Objects.
        
    * Das direkte Verwalten des Fensters oder dessen Events.

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
        
    * `ILogger`, `IEventBus`, `ITime`, `IFixedTime`, `IFrameTime` über den Konstruktor.
        
    * `IModuleContext` (liefert `WindowModule`) & `IModuleServices` (liefert `IRendererBackendServices`) in `Wire()`.
        
    * Konfiguration über `EngineConfig.Graphics`.
        
* **Output**:
    
    * `Backend` (`IRendererBackend`)
        
    * `Manager` (`RenderManager`)
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Nicht direkt im Modul; die Rendering-Performance wird im `RenderManager` und im jeweiligen Backend gehandhabt.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `WindowModule` muss vor dem Aufruf von `Activate()` erfolgreich initialisiert worden sein und ein gültiges `NativeHandle` bereitstellen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Vor der `Activate()`-Phase finden keinerlei GPU-Allokationen statt.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Das Modul durchläuft die Standard-Phasen:

1. **Build**: Übersprungen (*skipped*).
    
2. **Config**: Übersprungen (*skipped*, Parameter werden erst bei `Activate` aus `EngineConfig.Graphics` gelesen).
    
3. **Wire**: Auflösen von `WindowModule` und `IRendererBackendServices`.
    
4. **Validate**: Prüfung der erforderlichen `WindowModule`-Referenz.
    
5. **Activate**: Instanziierung von Resolver, Backend, `EngineFrameCycle` und `RenderManager`.
    
6. **Runtime**: Registrierung des `RenderManager` bei `IRuntimeRegistry`.
    
7. **Dispose**: Entsorgung des Managers und Referenzbereinigung.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Das fristgerechte Bereitstellen, Verknüpfen und Registrieren des Render-Subsystems.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Ohne dieses Modul gibt es kein aktives Grafik-Backend und es kann keine visuelle Ausgabe auf dem Bildschirm erfolgen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

[WindowModule] ➔ Activate() ➔ [IRendererBackendResolver] ➔ [IRendererBackend] ➔ [RenderManager] ➔ Runtime() ➔ [IRuntimeRegistry]

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    subgraph RendererModule Lifecycle
        RM[RendererModule]
        RM -->|1 Wire| R_Wire[Get WindowModule & BackendServices]
        RM -->|2 Validate| R_Val[Check WindowModule Non-Null]
        RM -->|3 Activate| R_Act[Create Backend & RenderManager]
        RM -->|4 Runtime| R_Run[Register in IRuntimeRegistry]
        RM -->|5 Dispose| R_Disp[Dispose RenderManager]
    end

    subgraph Dependencies & Output
        WM[WindowModule] -->|Provides NativeHandle| Resolver[IRendererBackendResolver]
        Services[IRendererBackendServices] -->|Creates| Resolver
        Resolver -->|Resolves via EngineConfig| Backend[IRendererBackend]
        Backend --> Manager[RenderManager]
        Time[ITime / IFixedTime / IFrameTime] --> FrameCycle[EngineFrameCycle]
        FrameCycle --> Manager
        Manager -->|Registered to| Registry[IRuntimeRegistry]
    end

    R_Wire --> WM
    R_Wire --> Services
    R_Act --> Resolver
    R_Run --> Registry

```

* **Interfaces**:
    
    * `IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IDisposableModule`
        
    * `IRendererBackendServices`, `IRendererBackendResolver`, `IRendererBackend`
        
    * `ITime`, `IFixedTime`, `IFrameTime`, `IEventBus`, `IRuntimeRegistry`
        


* **Klassen & Konfigurationen**:
    
    * `WindowModule`, `RenderManager`, `EngineFrameCycle`, `EngineConfig`
        