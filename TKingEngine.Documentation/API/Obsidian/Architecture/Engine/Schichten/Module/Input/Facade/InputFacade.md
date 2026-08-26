---
Datum: 30.07.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputDevice]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputSetMaps]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# 🧰 Input-Facade & Query-API

Die Dokumentation beschreibt die Klasse `InputFacade` sowie das Interface `IInputQuery` innerhalb des Input-Moduls der TKingEngine. Sie bilden die zentrale Laufzeitschnittstelle für den Zugriff auf Eingabezustände, Kontextverwaltung und Echtzeit-Hardware-Daten.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**:
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.API`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Facade`
        

### ❓ Warum existiert diese Klasse?

Die Klasse `InputFacade` existiert als zentrale Laufzeitfassade des Input-Subsystems für Laufzeitsysteme wie Gameplay- und Controller-Systeme.

Sie bündelt:

* Action-Abfragen über `InputActionHandle`.
    
* Action-Map-Erstellung und -Abfrage.
    
* Input-Kontextverwaltung.
    
* Direkten Zugriff auf Echtzeit-Maus- und Scrollzustände.
    
* Zurücksetzen des aktuellen Mausbewegungs-Deltas.
    

Die Fassade kapselt dadurch die interne Struktur des Input-Subsystems gegenüber den konsumierenden Laufzeitsystemen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInput` – *Zentraler API-Vertrag des Input-Subsystems.*
        
    * `IInputQuery` – *Vertrag für die Abfrage von Action-Zuständen.*
        
    * `IInputCreateMap` – *Vertrag für die Erstellung und Verwaltung von Action Maps.*
        
    * `IInputContext` – *Vertrag für die Verwaltung aktiver Input-Kontexte.*
        
    * `IInputMouseState` – *Vertrag für den Zugriff auf den aktuellen Mauszustand.*
        
    * `IInputScrollState` – *Vertrag für den Zugriff auf den aktuellen Scrollzustand.*
        
    * `IInputMouseControl` – *Vertrag für Steueroperationen am transienten Mauszustand.*
        
    * `IDisposable` – *Vertrag zur Bereinigung des lokalen Runtime-Caches.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
* **Feld-Beziehungen / Komponenten**:
    
    * `InputRegistry` – *Zentrale Registratur zur Verwaltung von Action Maps und Actions.*
        
    * `InputContextManager` – *Manager für den Lebenszyklus und die Aktivierung von Input-Kontexten.*
        
    * `InputState` – *Echtzeit-Container für Maus- und Scrollzustände.*
        
    * `Dictionary<InputActionHandle, InputAction>` – *Interner Cache zur Beschleunigung wiederholter Handle-Auflösungen.*
        

#### **Schnittstellen-Dokumentationen**

##### `IInput`

`IInput` bildet den zentralen öffentlichen API-Vertrag des Input-Subsystems. Das Interface kombiniert die spezialisierten Verträge für Action-Abfragen, Map-Erstellung, Kontextverwaltung sowie Maus- und Scrollzustände.

##### `IInputMouseControl`

`IInputMouseControl` stellt die Steueroperation `ResetMouseDelta()` bereit. Die konkrete Umsetzung erfolgt durch die zuständige Mauskomponente des Input-Backends.

Die `InputFacade` benötigt dafür keine direkte Backend-Referenz.

### ❓ Warum wurde diese Architektur entschieden?

Die Fassaden-Architektur wurde gewählt, um die konsumierenden Systeme von den internen Komponenten und konkreten Hardware-Backends des Input-Subsystems zu entkoppeln.

* **Gründe für das Design**:
      
    * **Zentrale API:** Laufzeitsysteme greifen über `IInput` auf die benötigten Eingabefunktionen zu.
        
    * **Fast-Path Caching:** Die `InputFacade` verwendet ein internes `Dictionary<InputActionHandle, InputAction>`, um bereits aufgelöste Actions wiederzuverwenden.
        
    * **Direkter Hardware-State-Zugriff:** Maus- und Scrollzustände werden direkt aus `InputState` gelesen und umgehen die semantische Action-Auswertung.
        
    * **Backend-Entkopplung:** Die `InputFacade` besitzt keine direkte Abhängigkeit zu einem konkreten Hardware-Backend.
        
    * **Gekapselte Mouse-Control:** Das Zurücksetzen des Maus-Deltas wird über den Mauszustand delegiert. Die konkrete Reset-Logik verbleibt bei der zuständigen Mausimplementierung.
        
* **Architekturänderung:** Die frühere explizite Bindung eines separaten Mouse-Delta-Control-Objekts über `SetDeltaControl(...)` wurde entfernt. Dadurch muss die Fassade keine Backend-Control-Referenz mehr verwalten.
    

### ❓ Fehlerverhalten?

* Ungültige `InputActionHandle` werden defensiv behandelt. Wird keine Action aufgelöst, liefern die Zustandsabfragen `false`.
    
* Die Konstruktorabhängigkeiten `registry`, `contextManager` und `state` werden mit `ArgumentNullException.ThrowIfNull(...)` validiert.
    
* Fehler aus den delegierten Komponenten werden von der `InputFacade` nicht abgefangen und an den Aufrufer weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die `InputFacade` delegiert eingehende Laufzeitanfragen an ihre internen Komponenten.

1. **Kontextoperationen** werden an den `InputMapContextManager` weitergereicht.
    
2. **Map-Operationen** werden an die `InputRegistry` weitergereicht.
    
3. **Action-Zustände** werden zunächst über den lokalen `handleCache` aufgelöst. Bei einem Cache-Miss wird die Action aus der `InputRegistry` bezogen.
    
4. **Maus- und Scrollzustände** werden direkt aus `InputState` gelesen.
    
5. **Maus-Delta-Reset** wird an `state.Mouse.ResetDelta()` delegiert. Die Fassade führt die eigentliche Reset-Logik nicht selbst aus.
    

### ❓ Welche Prozesse führt sie aus?

1. **RegisterContext / SetContext:** Delegiert Kontextoperationen an den `InputMapContextManager`.
    
2. **ResolveAction:** Prüft den `handleCache` und löst bei einem Cache-Miss die Action über die `InputRegistry` auf.
    
3. **IsActionPressed / Held / Released / DoublePressed / LongPressed:** Liest die entsprechenden Zustandsflags der aufgelösten `InputAction`.
    
4. **CreateMap / GetMap:** Delegiert Action-Map-Operationen an die `InputRegistry`.
    
5. **Position / MouseDelta:** Liest den aktuellen Mauszustand direkt aus `InputState`.
    
6. **ResetMouseDelta:** Delegiert das Zurücksetzen des Maus-Deltas an `state.Mouse.ResetDelta()`.
    
7. **ScrollDelta:** Liest den aktuellen Scrollzustand direkt aus `InputState`.
    
8. **Dispose:** Leert den lokalen `handleCache`.
    
* **Was darf sie nicht tätigen?**:
      
    * Sie darf keine konkrete Hardware-Backend-Implementierung direkt verwalten.
        
    * Sie darf keine eigene Maus-Delta-Reset-Logik parallel zur Mauszustandskomponente implementieren.
        
    * Sie darf die Lebensdauer der registrierten Action Maps nicht eigenständig beenden.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**:
    
    * Sie fungiert als Vermittler zwischen externen Laufzeitsystemen und den internen Komponenten des Input-Subsystems. Die eigentliche Eingabeverarbeitung verbleibt bei den zuständigen Input-Komponenten.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung einer zentralen Laufzeitschnittstelle für das Input-Subsystem.
        
    * Auflösung und Zwischenspeicherung von `InputAction` über `InputActionHandle`.
        
    * Weiterleitung von Kontext- und Map-Operationen.
        
    * Bereitstellung des direkten Zugriffs auf Maus- und Scrollzustände.
        
    * Weiterleitung des Maus-Delta-Resets an den zuständigen Mauszustand.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Verarbeitung roher Hardware-Eingaben.
        
    * Berechnung von Mausbewegungs-Deltas.
        
    * Speicherung des Hardwarezustands.
        
    * Konkrete Backend-Kommunikation.
        
    * Die interne Reset-Implementierung des Maus-Deltas.
        
    * Die logische Auswertung der Input Actions.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `InputContextHandle` und Map-Namen zur Kontextverwaltung.
        
    * `InputActionHandle` für Action-Abfragen.
        
    * Map-Name und Priorität zur Erstellung von Action Maps.
        
    * Aufrufe zum Zurücksetzen des Maus-Deltas.
        
* **Output**:
    
    * `bool` für Action-Zustände.
        
    * `Vec2F<double>` für Mausposition, Mausbewegung und Scrollbewegung.
        
    * `IInputMaps` für Action-Map-Zugriffe.
        
* **Datenfluss**:
    
    * Externe Laufzeitsysteme greifen über `InputFacade` auf das Input-Subsystem zu. Action-Anfragen werden über Cache und Registry aufgelöst, während Hardwarezustände direkt aus `InputState` gelesen werden.
        
    * Der Maus-Delta-Reset wird von der Fassade an den Mauszustand delegiert, wodurch die konkrete Backend-Implementierung außerhalb der Fassade verbleibt.
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Die Klasse verwendet ein nicht synchronisiertes `Dictionary<InputActionHandle, InputAction>` und besitzt keine expliziten Synchronisationsmechanismen.
    

### ❓ Hat es besondere Performance Regeln?

* **Fast-Path Caching:** Bereits aufgelöste `InputAction` werden direkt aus dem `handleCache` bezogen.
    
* **Direkter State-Zugriff:** Maus- und Scrollwerte werden ohne Durchlaufen der Action-Auswertung gelesen.
    
* **Keine Backend-Auflösung in der Fassade:** Die Fassade führt keine Hardware-Lookups oder Backend-Operationen für Maussteuerungen aus.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Instanzen von `InputRegistry`, `InputMapContextManager` und `InputState` müssen bei der Konstruktion vorhanden sein.
    
* Für `ResetMouseDelta()` muss der zugrunde liegende Mauszustand die entsprechende Reset-Operation bereitstellen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Bereits erfolgreich aufgelöste `InputActionHandle` werden innerhalb der Lebensdauer der `InputFacade` aus dem lokalen Cache wiederverwendet.
    
* **Garantie**: Die `InputFacade` besitzt keine direkte Abhängigkeit zu einer konkreten Hardware-Backend-Implementierung.
    
* **Garantie**: Das Zurücksetzen des Maus-Deltas wird an den zuständigen Mauszustand delegiert und nicht durch eine separate Backend-Referenz in der Fassade gesteuert.
    

---

## 🩷 Cycle

Nicht relevant.

Die Klasse implementiert keine eigenen Orchestrator- oder Lifecycle-Phasen. Sie stellt während der Laufzeit lediglich einen passiven Zugriffspunkt auf das Input-Subsystem bereit.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Laufzeit-Datenfluss zwischen externen Konsumenten, der `InputFacade` und den internen Input-Komponenten.

```mermaid
graph TD
    Client[Runtime System / Gameplay] -->|1 Query via Handle| Facade[InputFacade]
    Client -->|2 Direct Vector Query| Facade
    Client -->|3 Context Control| Facade

    Facade -->|Cache Check| Cache[(handleCache)]
    Cache -.->|Miss: Fetch Action| Registry[InputRegistry]
    
    Facade -->|Read Direct Vector| State[InputState]
    Facade -->|Delegate Context Operations| ContextMgr[InputContextManager]

```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    subgraph Interfaces
        IInputQuery .-> InputFacade
        IInput .-> InputFacade
        IDisposable .-> InputFacade
    end

    subgraph Internal Dependencies
        InputFacade --> Registry[InputRegistry]
        InputFacade --> ContextMgr[InputContextManager]
        InputFacade --> State[InputState]
        InputFacade --> DeltaControl[IInputMouseDeltaResetControl]
    end

    subgraph Handles & Types
        InputFacade --> ActionHandle[InputActionHandle]
        InputFacade --> ContextHandle[InputContextHandle]
        InputFacade --> Vec[Vec2D<double>]
    end

```

* **Interfaces**:
    
    * `IInput`
        
    * `IInputQuery`
        
    * `IInputCreateMap`
        
    * `IInputContext`
        
    * `IInputMouseState`
        
    * `IInputScrollState`
        
    * `IInputMouseControl`
        
    * `IDisposable`
        

* **Klassen & Structs**:
    
    * `InputRegistry`
        
    * `InputContextManager`
        
    * `InputState`
        
    * `InputAction`
        
    * `InputActionHandle`
        
    * `InputContextHandle`
        
    * `IInputMaps`
        
    * `Vec2D<double>`
        

---
