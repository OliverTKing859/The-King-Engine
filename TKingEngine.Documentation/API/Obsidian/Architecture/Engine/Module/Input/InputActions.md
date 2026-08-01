---
Datum: 30.07.2026
Siehe auch:
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputContext]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# 🗺️ Input-Action-System

Das **Input-Action-System** besteht aus den Kernkomponenten `InputAction` und `InputActionMap` sowie den dazugehörigen Abstraktionen. Es ermöglicht die Entkopplung physischer Hardware-Eingaben von semantischen Gameplay-Aktionen innerhalb der Engine.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions` & `Modules.Input`
    
* **Namespace**:
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.Action`, `TKingEngine.Abstractions.Module.Input.Action.Type`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Actions`
        

### ❓ Warum existiert diese Klasse?

Das System existiert, um physische Hardware-Eingaben (Tastatur, Maus, Gamepad) von der semantischen Spiellogik zu trennen. `InputAction` übersetzt Hardwarezustände in semantische Zustände und Ereignisse. `InputActionMap` organisiert und verwaltet diese Aktionen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputAction` – *Fluent-Binding-Schnittstelle zum Anbinden physischer Eingabegeräte an semantische Aktionen.*
        
    * `IInputActionMap` – *Schnittstelle zur Registrierung, Gruppierung und Zustandsteuerung von Input-Aktionen.*
        
* **Enums & Typen**:
    
    * `InputActionType` – *Definiert das Aktivierungs- und Gestenmodell einer Aktion (`Pressed`, `Held`, `Released`, `LongPress`, `DoublePress`, `Axis`).*
        
* **Klasseneigenschaften**:
    
    * `InputAction`: `sealed` (Implementiert `IInputAction`).
        
    * `InputActionMap`: `sealed` (Implementiert `IInputActionMap`).
        
* **Angebundene Datenstrukturen & Analysetypen**:
    
    * `InputBinding`, `KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`, `GamepadAxisBinding` – *Konkrete physische Bindungsdefinitionen.*
        
    * `InputAnalyzer` – *Analyse-Kontext zur Auswertung der physischen Eingabezustände.*
        

### ❓ Warum wurde diese Architektur entschieden?

Das Design basiert auf dem **Fluent Builder Pattern** und einer kontextbezogenen Gruppierung.

**Gründe für das Design:**

* **Entkopplung**: Gameplay-Code verarbeitet semantische Aktionen, ohne Kenntnis über die konkrete Hardware zu benötigen.
    
* **Fluent API**: Das Anbinden von Eingabegeräten erfolgt typsicher und verkettet über die `IInputAction`-Schnittstelle (`AddKey`, `AddMouse`, `AddGamepad`, `AddAxis`).
    
* **Kontextsteuerung**: `InputActionMap` erlaubt das gebündelte Aktivieren oder Deaktivieren ganzer Eingabekontexte (z. B. UI, Fahrzeugsteuerung, Kampf) inklusive Priorisierung.
    

### ❓ Fehlerverhalten?

* Im Quellcode sind keine expliziten `try-catch`-Blöcke enthalten.
    
* **Doppelte Registrierung**: Bei der Registrierung einer bereits vorhandenen Aktion in `InputActionMap` wird eine Warnung ausgegeben und die bestehende Aktionsinstanz zurückgegeben.
    
* **Zerstörter Zustand**: Wenn `InputActionMap` als zerstört markiert ist (`IsDestroyed == true`), bricht die `Evaluate`-Methode sofort ab und gibt `false` zurück.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`InputActionMap` verwaltet eine Liste (`actions`) sowie ein Dictionary (`actionLookup`) von `InputAction`-Instanzen. Während des Frame-Durchlaufs wird `Evaluate(InputAnalyzer)` aufgerufen. `InputActionMap` iteriert über alle enthaltenen Aktionen und leitet die Auswertung an `InputAction.Evaluate` weiter. `InputAction` prüft anhand ihres `InputActionType` die gebundenen Eingaben ab, aktualisiert boolesche Zustände (`IsActive`, `JustPressed`, `JustReleased`, `IsDoublePressed`, `IsLongPressed`) oder analoge Werte und aktualisiert Statusflags und löst – abhängig vom Aktionstyp – Ereignisse aus.

### ❓ Welche Prozesse führt sie aus?

1. **Register / Add:** Registriert neue Aktionen oder fügt bestehende Instanzen der Map hinzu.
    
2. **Enable / Disable / SetEnabled:** Steuert die Evaluierungsbereitschaft einer `InputActionMap`.
    
3. **Evaluate (Button-Logik):** Wertet digitale Tastenbindungen aus, setzt Timing- und Flanken-Flags und löst bei Zustandswechseln das `Triggered`-Event aus. Pressed- und Released-Aktionen lösen zusätzlich das Triggered-Ereignis aus.
    
4. **Evaluate (Achsen-Logik):** Summiert analoge Achsenwerte, clampet das Ergebnis auf den Bereich `[-1.0, 1.0]`, wendet Rausch-Epsilon-Filterung (`0.001`) an und feuert `AxisStarted`, `AxisStopped` oder `AxisChanged`.
    
5. **Consume / ResetConsumption:** Bietet die Möglichkeit, eine Aktion für den restlichen Frame als konsumiert zu markieren, um eine Mehrfachauswertung zu unterbinden. Stellt Methoden bereit, um eine Aktion manuell als konsumiert oder wieder freizugeben.
    
6. **Clear / Destroy:** Setzt Ereignis-Abonnements zurück und gibt die internen Datenspeicher frei.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie verarbeitet Rohdaten des `InputAnalyzer` und stellt aufbereite Zustandsevents für das Gesamtsystem bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Verwaltung der Zuordnung von semantischen Namen zu physischen Eingabebindungen.
        
    * Frame-genaue Auswertung von Tasten- und Achsenzuständen.
        
    * Aggregation der von den Bindungen gelieferten Gesteninformationen. (`DoublePress`, `LongPress`).
        
    * Gewährleistung der Priorisierung und Aktivierung von Action Maps.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das direkte Auslesen von Betriebssystem- oder Hardware-Treibern (überlässt dies dem `InputAnalyzer`).
        
    * Das Verwalten von Modul-Lifecycles außerhalb des Input-Domänenkontexts.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Hardware-Tasten und -Achsen (`KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis`) über die Fluent-API.
        
    * `InputAnalyzer` als Parameter in `Evaluate()`.
        
* **Output**:
    
    * Status-Properties: `IsActive`, `IsHeld`, `JustPressed`, `JustReleased`, `IsDoublePressed`, `IsLongPressed`, `Consumed`.
        
    * Events: `Triggered`, `AxisStarted`, `AxisStopped`, `AxisChanged`.
        

* **Datenfluss**: Hardware-Eingaben werden über den `InputAnalyzer` in `Evaluate()` hineingereicht, gegen die registrierten Bindungen abgeglichen und in boolesche Zustände, Flankensignale oder auf den gültigen Wertebereich begrenzte Achsenwerte.

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Es existiert keine explizite Thread-Synchronisierung im Quellcode.
    

### ❓ Hat es besondere Performance Regeln?

* Instanziierung von Bindungs- und Aktionslisten erfolgt mit vordefinierten Anfangskapazitäten (`buttonBindings = new(4)`, `axisBindings = new(2)`, `actions = new(16)`), um GC-Allokationen zu minimieren.
    
* Die Evaluierungsschleifen nutzen direkte Index-Zugriffe (`for`-Schleifen mit gecachtem `Count`), um Enumerator-Allokationen während des Frame-Ticks zu vermeiden.
    
* Analoge Achsenwerte verwenden eine Epsilon-Schwelle (`AxisChangeEpsilon = 0.001`), um unberechtigte `AxisChanged`-Events durch analoges Rauschen zu verhindern.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Erfordert eine gültige Instanz von `InputAnalyzer` bei der Durchführung von `Evaluate()`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Eindeutigkeit**: Ein Aktionsname ist innerhalb einer `InputActionMap` eindeutig.
    
* **Wertebereichsgarantie**: Analoge Achsenwerte werden stets strikt auf den Bereich `[-1.0, 1.0]` begrenzt.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Das Input-Action-System folgt dem per-frame Evaluierungs-Cycle:

1. Evaluate()
    
    * Consumption wird zurückgesetzt.
        
    * Bindings werden ausgewertet.
        
2. `Evaluate` (Auswertung aller Bindungen und Zustandserneuerung).
    
3. `Consume` (Optionale Konsumierung der Aktion während der Frame-Verarbeitung).
    
4. `Reset` / `Clear` / `Destroy` (Aufräumarbeiten bei Entsorgung).
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie wertet die vom InputAnalyzer bereitgestellten Eingabezustände gegen ihre registrierten Bindings aus.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird die Auswertung nicht pro Frame aufgerufen, verbleiben die Zustandsparameter (`JustPressed`, `JustReleased`, etc.) auf veralteten Werten und Ereignisse werden nicht ausgelöst.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

[InputAnalyzer] ➔ Evaluate() ➔ [InputActionMap] ➔ Evaluate() ➔ [InputAction] ➔ Bindings prüfen ➔ State / Events feuern

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    IInputActionMap .-> InputActionMap
    IInputAction .-> InputAction

    InputActionMap -->|enthält| InputAction
    InputActionMap -->|nutzt| InputActionType

    InputAction -->|nutzt| InputActionType
    InputAction -->|verwendet| InputAnalyzer
    InputAction -->|enthält| InputBinding
    InputAction -->|enthält| GamepadAxisBinding
```

* **Interfaces**:
    
    * `IInputAction`
        
    * `IInputActionMap`
        
* **Enums**:
    
    * `InputActionType`
        
* **Klassen**:
    
    * `InputAction`
        
    * `InputActionMap`
        

---
