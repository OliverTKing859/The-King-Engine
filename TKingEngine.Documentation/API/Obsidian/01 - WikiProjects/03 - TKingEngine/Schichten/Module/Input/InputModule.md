---
Datum: 27.07.2026
Siehe auch:
  - "[[CursorModule]]"
  - "[[RendererModule]]"
  - "[[WindowModule]]"
  - "[[RuntimeRegistry]]"
Tags:
  - Documentation
  - Module
  - Module
  - Input
  - TKE
---

# 🎮 InputModule (`TKingEngine.Modules.Input`)

Die Implementierung liegt in `TKingEngine.Modules/Input/InputModule.cs`. Composition übergibt eine neutrale `InputSettings.Provider`-Auswahl; die Silk.NET-Implementierung und Auflösung verbleiben in `TKingEngine.Infrastructure`.

Das `InputModule` fungiert als reine Orchestrierungsschicht für das **Input-Subsystem** der Engine. Es verbindet native Eingabegeräte (z. B. Tastatur, Maus) mit der internen Input-Pipeline, verwaltet den Lebenszyklus der Eingabeverarbeitung und stellt eine vereinheitlichte Schnittstelle (`IInput`) für das Gameplay bereit.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `TKingEngine.Modules`
    
* **Namespace**: `TKingEngine.Modules.Input`
    
    * **Klasse**: `InputModule`
        
    * **Implementierung**: Implementiert alle Kern-Lifecycle-Interfaces (`IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IDisposableModule`).
        

### ❓ Warum existiert diese Klasse?

Das `InputModule` wurde geschaffen, um den kompletten Lebenszyklus der Eingabeverarbeitung zu kapseln. Es sorgt für eine saubere Entkopplung zwischen der nativen Fenster-/Betriebssystem-Schicht (z. B. Silk.NET) und der internen Engine-Logik. Dadurch können andere Systeme sicher auf Eingabedaten zugreifen, ohne direkte Abhängigkeiten zu nativen Hardware-Schnittstellen zu besitzen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * Gebunden an die Lifecycle-Interfaces des `Composition`-Frameworks.
        
    * Öffentliche Fassade: `IInput` (wird von externen Gameplay-Modulen konsumiert).
        
* **Klasseneigenschaften**:
    
    * `internal sealed class InputModule`
        
* **Direkte Beziehungen**:
    
    * `ILogger` – *Wird zur Diagnose und Protokollierung der Modul-Phasen verwendet.*
        
    * `WindowModule` – *Liefert den nativen `InputContext` des Fensters zur Bindung der Hardware-Geräte.*
        
    * `IInputBackendServices` & `IInputBackendResolver` – *Dienste zur dynamischen Auflösung und Erzeugung des konkreten Input-Backends (z. B. Silk.NET).*
          
    * `InputDevice` – *Verwaltet den Lebenszyklus der vom Backend bereitgestellten Eingabegeräte, einschließlich Geräteanbindung, Initialisierung, Polling, Event-Registrierung und Entsorgung.*
        
    * `InputState` – *Rohdaten-Container zur Nachverfolgung der aktuellen Eingabezustände.*
        
    * `InputRegistry` – *Verwaltet abstrakte Bindings und benutzerdefinierte Action-Mappings.*
        
    * `InputAnalyzer` – *Verarbeitet Flankenerkennung (Pressed/Released) und Zustandsanalysen.*
        
    * `InputContextManager` – *Steuert Eingabekontexte und dynamisches Umschalten.*
        
    * `InputFacade` & `IInput` – *Bietet eine sichere, vereinheitlichte API für Lesezugriffe.*
        
    * `InputManager` – *Haupt-Controller für das Polling vor und Nacharbeiten nach Frame-Updates.*
        
    * `IRuntimeRegistry` – *Registrierungsstelle für PreUpdate-, PostUpdate- und Initialisierungs-Schleifen.*
        

### ❓ Warum wurde diese Architektur entschieden?

Die Aufteilung in Pipeline-Komponenten (`State`, `Registry`, `Analyzer`, `Facade`, `Manager`) gepaart mit abstrakten Backend-Services bietet eine vollständige Entkopplung:

* **Klare Phasentrennung:** In `Wire()` wird der vollständige plattformunabhängige Input-Stack aufgebaut. Native Hardware-Allokationen und Events werden erst in `Activate()` gebunden, wenn das Fenster bereitsteht.
    
* **Saubere Kapselung:** Externe Engine-Module sehen nur die lesende Schnittstelle `IInput`, was unerwünschte Manipulationen des Eingabezustands verhindert.
    
* **Doppelte Schleifenbindung:** Durch die Trennung in `PreUpdate` (Polling & Flankenauswertung) und `PostUpdate` (Zurücksetzen von Maus-Deltas) bleiben Eingabezustände während eines Frames absolut konsistent.
    

### ❓ Fehlerverhalten?

* `Validate()`: Wirft eine `ArgumentNullException`, falls `Manager` oder `Facade` in der Phase `Wire()` nicht erfolgreich erzeugt werden konnten.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Das Modul durchläuft die phasenbasierten Lifecycle-Methoden des `EngineOrchestrator`:

1. **Wire:** Erstellt den internen Input-Stack (`State`, `Registry`, `Analyzer`, `ContextManager`, `Facade`, `Manager`) und bezieht den Fenster-Kontext sowie die Backend-Services.
    
2. **Validate:** Validiert die Erzeugung aller Kernkomponenten.
    
3. **Activate:** Erzeugt über den Resolver das Input-Backend, initialisiert native Geräte und bindet sie sowie die Maus-Delta-Steuerung an den `InputManager`.
    
4. **Runtime:** Trägt den `InputManager` in die Runtime-Schleife ein.
    

### ❓ Welche Prozesse führt sie aus?

1. **Wire:** Liest Configuration- und Window-Contracts über `IModuleContext`; `IInputBackendServices` und Threading kommen getrennt aus `IServiceContext`. Instanziiert die Input-Pipeline (`InputState` ➔ `InputRegistry` ➔ `InputAnalyzer` ➔ `InputContextManager` ➔ `InputFacade` ➔ `InputManager`).
    
2. **Validate:** Prüft `Manager` und `Facade` mit `ArgumentNullException.ThrowIfNull`.
    
3. **Activate:** Erstellt den Resolver, konfiguriert die aktiven Eingabegeräte (Keyboard und Maus aktiviert, Gamepad deaktiviert), löst `SilkNetInputSettings` auf, initialisiert das Backend, verbindet die Geräte mit dem `Manager` und setzt die Fassade `Input`.
    
4. **Runtime:** Registriert den `Manager` bei `IRuntimeRegistry` als `Initializable`, `PreUpdate` und `PostUpdate`.
    
5. **Dispose:** Ruft `Dispose()` am `InputManager` auf, um physische Geräte abzukoppeln und Speicher freizugeben.
    
* **Was darf sie nicht tätigen?**:
    
    * Darf in `Wire()` **keine** nativen OS- oder Hardware-Allokationen vornehmen.
        
    * Darf **keine** direkten Zeichen- oder Grafikbefehle verarbeiten.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie baut die Input-Infrastruktur für die gesamte Engine auf und stellt den lesenden Eingabezustand für alle anderen Module bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die Lifecycle-Orchestrierung des Input-Subsystems.
        
    * Das Verbinden des nativen Window-Input-Kontextes mit dem Backend.
        
    * Das Bereitstellen der öffentlichen Fassade `IInput`.
        
    * Die Registrierung der Pre- and Post-Update-Schleifen in der Runtime.
        


* **Ausdrücklich nicht verantwortlich für**:
    
    * Das direkte Erzeugen oder Verwalten des Fensters selbst.
        
    * Die Ausführung von Gameplay-Reaktionen auf Eingaben.
        


### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger` über den Konstruktor.
        
    * `IServiceContext` für `IInputBackendServices` und Threading in `Wire`; `IModuleContext` für Module-Contracts in `Wire`.
        
    * `window.InputContext` zur Geräteanbindung.
        


* **Output**:
    
    * `State` (`InputState`)
        
    * `Registry` (`InputRegistry`)
        
    * `Analyzer` (`InputAnalyzer`)
        
    * `ContextManager` (`InputContextManager`)
        
    * `Manager` (`InputManager`)
        
    * `Facade` (`InputFacade`)
        
    * `Input` (`IInput` — Öffentliche Hauptschnittstelle)
        



---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Das Modul erzeugt während des laufenden Frames keine Garbage-Collection-Allocations. Das Polling und die Flankenauswertung im `InputManager` sind auf hohe Performance ausgelegt.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Das `WindowModule` muss in der Phase `Wire()` verfügbar sein und in der Phase `Activate()` einen gültigen `InputContext` bereitstellen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Externe Module erhalten über `IInput` ausschließlich lesenden Zugriff auf den Zustand.
    
* **Garantie**: Vor der Phase `Activate()` finden keine nativen Geräte-Bindings statt.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. **Build**: Übersprungen (*skipped*).
    
2. **Config**: Übersprungen (*skipped*).
    
3. **Wire**: Erzeugung der internen Pipeline-Komponenten und Auflösung der Services.
    
4. **Validate**: Null-Prüfung der kritischen Referenzen.
    
5. **Activate**: Backend-Auflösung, native Gerätbindung und Vorbereitung der Fassade.
    
6. **Runtime**: Registrierung bei `IRuntimeRegistry` (`Initializable`, `PreUpdate`, `PostUpdate`).
    
7. **Dispose**: Abkoppeln der Geräte und Entsorgung des `InputManager`.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Das kontrollierte Bereitstellen, Verknüpfen und Registrieren des Input-Subsystems.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Ohne dieses Modul stehen der Engine keine Eingabedaten von Tastatur, Maus oder anderen Eingabegeräten zur Verfügung.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

[WindowModule] ➔ Activate() ➔ [IInputBackendResolver] ➔ [InputBackend] ➔ [InputManager] ➔ Runtime() ➔ [IRuntimeRegistry] (Pre/PostUpdate)

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    subgraph InputModule Lifecycle
        IM[InputModule]
        IM -->|1 Wire| I_Wire[Construct Stack: State, Registry, Analyzer, Manager]
        IM -->|2 Validate| I_Val[Check Manager & Facade Non-Null]
        IM -->|3 Activate| I_Act[Resolve Backend & Attach Devices]
        IM -->|4 Runtime| I_Run[Register PreUpdate/PostUpdate in Registry]
        IM -->|5 Dispose| I_Disp[Dispose InputManager]
    end

    subgraph Dependencies & Output
        WM[WindowModule] -->|Provides InputContext| Resolver[IInputBackendResolver]
        Services[IInputBackendServices] -->|Creates| Resolver
        Resolver -->|Resolves Settings| Backend[InputBackend]
        Backend -->|GetDevices / MouseDelta| Manager[InputManager]
        
        Manager -->|Updates| State[InputState]
        Manager -->|Uses| Analyzer[InputAnalyzer]
        
        Facade[InputFacade] -->|Exposes| IInput[IInput Interface]
        Manager -->|Registered to| Registry[IRuntimeRegistry]
    end

    I_Wire --> WM
    I_Wire --> Services
    I_Act --> Resolver
    I_Run --> Registry

```

* **Interfaces**:
    
    * `IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IDisposableModule`
        
    * `IInputBackendServices`, `IInputBackendResolver`, `IInput`
        
    * `IRuntimeRegistry`, `ILogger`
        


* **Klassen & Konfigurationen**:
    
    * `WindowModule`, `InputState`, `InputRegistry`, `InputAnalyzer`, `InputContextManager`, `InputFacade`, `InputManager`, `SilkNetInputSettings`, `InputDeviceConfig`
        

---
