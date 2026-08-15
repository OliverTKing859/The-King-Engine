---
Datum: 30.07.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputDevice]]"
  - "[[InputManager]]"
  - "[[InputMapContext]]"
  - "[[InputMaps]]"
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

* **Engine Layer**: `Modules` / `Abstractions`
    
* **Namespace**:
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.API`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Facade`
        

### ❓ Warum existiert diese Klasse?

Die Klasse `InputFacade` existiert als zentrale Laufzeitfassade des Input-Subsystems für Laufzeitsysteme (wie z. B. Gameplay-Loops oder Controller). Sie bündelt Action-Abfragen, Kontextverwaltung sowie direkten Zugriff auf Echtzeit-Hardwaredaten., Action-Map-Registrierungen, Kontextwechsel sowie direkte Echtzeit-Hardwaredaten (Mausposition und -deltas) in einer einzigen Schnittstelle, um die zugrunde liegende Komplexität der Subsysteme zu kapseln.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInput` – *Umfassendes Hauptinterface für das Input-System (erbt u. a. von `IInputQuery`).*
        
    * `IInputQuery` – *Schnittstelle für die allokationsfreie Abfrage von Action-Zuständen über Handles.*
        
    * `IDisposable` – *Schnittstelle zur Bereinigung interner Caches bei System-Teardown.*
        
    * `IInputMouseDeltaResetControl` – *Steuerungsschnittstelle zum Zurücksetzen von Mausdeltas.*
        
    * `IInputActionMap` – *Vertrag für erstellerte und abgerufene Action Maps.*
        

* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        

* **Feld-Beziehungen / Komponenten**:
    
    * `InputRegistry` – *Zentrale Registratur zur Verwaltung von Action Maps und Actions.*
        
    * `InputContextManager` – *Manager für den Lebenszyklus und die Aktivierung von Input-Kontexten.*
        
    * `InputState` – *Echtzeit-Container für Maus- und Scrollzustände.*
        
    * `Dictionary<InputActionHandle, InputAction>` – *Interner Cache zur Beschleunigung wiederholter Handle-Auflösungen.*
        

#### **Schnittstellen-Dokumentationen**

##### `IInputQuery`

Das Interface `IInputQuery` ist ein Teilvertrag von `IInput` und definiert die Methoden zur Abfrage von tastatur-, maus- oder gamepadbasierten Action-Zuständen über `InputActionHandle`. Es ermöglicht Framework-Komponenten den direkten, perfekten Lesezugriff ohne Speicherallokationen während der Frame-Verarbeitung.

### ❓ Warum wurde diese Architektur entschieden?

Die Fassaden-Architektur wurde gewählt, um eine klare Entkopplung zwischen Konsumenten (z. B. Gameplay-Code) und der internen Verarbeitungslogik (Registry, Context Manager, State Container) zu erzielen.

* ***Gründe für das Design:**
    
    * **Fast-Path Caching:** Die `InputFacade` nutzt ein internes `Dictionary<InputActionHandle, InputAction>`, um teure Suchen in der `InputRegistry` ab dem zweiten Aufruf zu vermeiden (Allokation reduziert wiederholte Registry-Lookups und ermöglicht konstante Zugriffszeiten nach der ersten Auflösung.).
        
    * **Direkter Hardware-Bypass:** Hardware-Vektoren (`Position`, `MouseDelta`, `ScrollDelta`) werden ohne Durchlaufen der Action-Pipeline direkt aus dem `InputState` ausgelesen, um maximale Performance zu garantieren.
        
    * **Fokussierte Schnittstellen:** Über Schnittstellen wie `IInputQuery` können Systeme, die lediglich Abfragerechte benötigen, minimalistisch versorgt werden.
        

### ❓ Fehlerverhalten?

* Die Klasse behandelt ungültige Action-Handles defensiv. Kann eine Action nicht aufgelöst werden, liefern sämtliche Zustandsabfragen `false`.
    
* Bei Aufrufe über ungültige Handles, die von `registry.GetAction(...)` als `null` aufgelöst werden, geben die Abfragemethoden (`IsActionPressed`, `IsActionHeld`, etc.) über den Null-Conditional-Operator (`?.`) sicher `false` zurück, ohne eine `NullReferenceException` zu werfen.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die `InputFacade` delegiert eingehende Aufrufe an ihre internen Komponenten:

1. **Kontext-Aktionen** werden an den `InputContextManager` weitergereicht.
    
2. **Map-Aktionen** werden an die `InputRegistry` weitergereicht.
    
3. **Action-Zustände** werden aufgelöst, indem zuerst das lokale `handleCache`-Dictionary geprüft wird. Bei einem Cache-Miss wird die Action aus der `InputRegistry` geholt und für zukünftige Frames im Cache abgelegt.
    
4. **Hardware-Daten** werden direkt aus dem `InputState` ausgelesen.
    

### ❓ Welche Prozesse führt sie aus?

1. **RegisterContext / EnableContext / DisableContext:** Delegiert Kontextoperationen an den `contextManager`.
    
2. **ResolveAction:** Prüft das `handleCache`. Speichert noch nicht gepufferte `InputAction`-Referenzen nach dem Erstabruf aus der Registry.
    
3. **IsActionPressed / Held / Released / DoublePressed / LongPressed:** Evaluierte die gepufferte `InputAction` hinsichtlich ihrer aktuellen Zustandsflags (`JustPressed`, `IsHeld`, `JustReleased`, `IsDoublePressed`, `IsLongPressed`).
    
4. **CreateMap / GetMap:** Delegiert die Erstellung und Abfrage von Action Maps an die `registry`.
    
5. **SetDeltaControl / DeltaPositionReset:** Bindet und steuert das Zurücksetzen der Mausdeltas über ein `IInputMouseDeltaResetControl`-Objekt.
    
6. **Dispose:** Leert das interne `handleCache`-Dictionary.
    
* **Was darf sie nicht tätigen?**: Die Klasse darf die Lebensdauer von registrierten Action Maps in der Registry nicht eigenständig beenden/entsorgen; sie bereinigt bei `Dispose` ausschließlich ihre eigenen lokalen Caches.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie fungiert als Vermittler (Facade/Gateway) für das gesamte Input-Subsystem zugunsten externer Aufrufer.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung einer zentralen Laufzeitschnittstelle zur Abfrage von Action-Zuständen.
        
    * Zwischenspeicherung (Caching) von Action-Lookups über `InputActionHandle`.
        
    * Bereitstellung des direkten Zugriffs auf Echtzeit-Maus- und Scrollvektoren.
        
    * Weiterleitung von Kontext- und Map-Verwaltungsbefehlen.
        

* **Ausdrücklich nicht verantwortlich für**:
    
    * Die primäre Speicherung oder Auswertung von Roheingaben (liegt bei `InputState` bzw. der Eingabepipeline).
        
    * Die logische Auswertung und Validierung von Kontextebenen (liegt bei `InputContextManager`).
        
    * Die physische Verwaltung der Registraturdaten (liegt bei `InputRegistry`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `InputContextHandle` und Map-Namen zur Kontextverwaltung.
        
    * `InputActionHandle` für Action-Abfragen.
        
    * `IInputMouseDeltaResetControl` zur Bindung der Delta-Steuerung.
        
    * `name` und `priority` zur Map-Erstellung.
        
* **Output**:
    
    * `bool` (Zustandsrückmeldungen wie Pressed, Held, Released etc.).
        
    * `Vec2D<double>` für Position, MouseDelta und ScrollDelta.
        
    * `IInputActionMap` bei der Erstellung oder Abfrage von Action Maps.
        
* **Datenfluss**: Externe Anfragen gehen über die Methoden der `InputFacade` ein, welche entweder direkt den `InputState` ausliest, Daten aus dem `handleCache` auflöst oder Steuerbefehle an den `InputContextManager` bzw. die `InputRegistry` durchreicht.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Die Klasse und das interne `Dictionary<InputActionHandle, InputAction>` weisen keine expliziten Synchronisationsmechanismen auf. Aufrufe und Cache-Auflösungen müssen im dafür vorgesehenen Thread (Haupt-/Game-Thread) erfolgen.
    

### ❓ Hat es besondere Performance Regeln?

* Fast-Path Caching: Wiederholte Abfragen desselben `InputActionHandle` werden direkt aus dem internen Cache aufgelöst und umgehen weitere Registry-Lookups.
    
* Allokationsfreie Abfragen: Methoden zur Abfrage von Action-Zuständen und Hardware-Vektoren erzeugen keine Garbage-Collection-Allokationen.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Instanzen von `InputRegistry`, `InputContextManager` und `InputState` müssen bei der Konstruktion übergeben werden.
    
* Zur Ausführung von `DeltaPositionReset` muss zuvor ein gültiger Controller mittels `SetDeltaControl` injiziert worden sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Bereits aufgelöste `InputActionHandle` werden innerhalb der Lebensdauer der `InputFacade` aus dem internen Cache wiederverwendet.
    

---

## 🩷 Cycle

Nicht relevant. Die Klasse implementiert keine Orchestrator- oder Lifecycle-Phasen (wie Tick oder Render) selbst, sondern dient als rein passiver Service/Anbieter für Zustandsabfragen und Befehlsweiterleitungen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das folgende Diagramm beschreibt den Daten- und Aufruffluss durch die `InputFacade`:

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
    
    * `IInputQuery`
        
    * `IInput`
        
    * `IInputActionMap`
        
    * `IInputMouseDeltaResetControl`
        
    * `IDisposable`
        

* **Klassen & Structs**:
    
    * `InputRegistry`
        
    * `InputContextManager`
        
    * `InputState`
        
    * `InputAction`
        
    * `InputActionHandle`
        
    * `InputContextHandle`
        
    * `Vec2D<double>`
        

---
