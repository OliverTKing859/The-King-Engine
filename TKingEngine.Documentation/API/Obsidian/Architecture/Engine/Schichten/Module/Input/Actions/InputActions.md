---
Datum: 30.07.2026
Aktualisiert: 12.08.2026
Siehe auch:
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputDevice]]"
  - "[[InputFacade]]"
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

# 🗺️ Input-Action-System

Das **Input-Action-System** stellt die semantische Ebene des Input-Moduls der TKingEngine dar. Die Klasse `InputAction` aggregiert eine oder mehrere physische `InputBinding`-Definitionen zu einer logischen Gameplay-Aktion.

Eine Aktion kann dabei entweder digitale Button-Bindings oder analoge Gamepad-Achsen enthalten. Die eigentliche Hardware- und Zustandsanalyse wird durch den `InputAnalyzer` durchgeführt, während `InputAction` die Ergebnisse auf einen gemeinsamen Action-State abbildet und entsprechende Events auslöst.

`InputAction` unterstützt dabei:

* digitale Zustände (`IsHeld`, `JustPressed`, `JustReleased`)
    
* spezialisierte Gesten (`IsDoublePressed`, `IsLongPressed`)
    
* analoge Achsenwerte
    
* Frame-basierte Zustandsübergänge
    
* Action-Consumption
    
* Ereignisse für digitale und analoge Eingaben
    
* Fluent-Konfiguration über `AddKey`, `AddMouse`, `AddGamepad` und `AddAxis`
    

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**:
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.Action`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Actions`
        

### ❓ Warum existiert diese Klasse?

`InputAction` existiert, um mehrere physische Eingabemöglichkeiten zu einer einzigen semantischen Aktion zusammenzufassen.

Beispielsweise kann eine Aktion `"Jump"` gleichzeitig an:

* `Space`
    
* `Mouse.Left`
    
* `Gamepad.A`
    

gebunden werden.

Der Gameplay-Code muss dadurch nicht wissen, welches physische Gerät die Aktion ausgelöst hat. Er arbeitet ausschließlich mit dem semantischen Zustand der `InputAction`.

Zusätzlich übernimmt `InputAction` die Aggregation mehrerer Bindings und die Ableitung eines gemeinsamen Frame-Zustands.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputAction` – *Öffentlicher Vertrag zum Konfigurieren einer InputAction.*
        
* **Abhängigkeiten / Assoziationen**:
    
    * `InputBinding` – *Abstrakte Basis aller digitalen Bindings.*
        
    * `KeyCodeBinding` – *Tastatur-Binding.*
        
    * `MouseButtonBinding` – *Maus-Binding.*
        
    * `GamepadButtonBinding` – *Gamepad-Button-Binding.*
        
    * `GamepadAxisBinding` – *Analoges Gamepad-Axis-Binding.*
        
    * `InputAnalyzer` – *Stellt den aktuellen Hardware- und Analysezustand für die Evaluation bereit.*
        
    * `InputActionType` – *Definiert das Verhalten bzw. Trigger-Modell der Aktion.*
        
    * `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` – *Hardwarebezogene Typen für die Fluent-Binding-API.*
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur trennt die Verantwortlichkeiten zwischen **Hardwareanalyse**, **Binding-Definition** und **semantischer Aktion**.

* **`InputAnalyzer`** kennt den aktuellen Hardwarezustand.
    
* **`InputBinding`** beschreibt, wie ein bestimmter physischer Input ausgewertet wird.
    
* **`InputAction`** aggregiert mehrere Bindings zu einer logischen Aktion.
    
* **Gameplay-Code** arbeitet anschließend mit den semantischen Action-Zuständen.
    

### ❓ Fehlerverhalten?

* Im Quellcode sind keine expliziten `try-catch`-Blöcke enthalten.
    
* **Doppelte Registrierung**: Bei der Registrierung einer bereits vorhandenen Aktion in `InputActionMap` wird eine Warnung ausgegeben und die bestehende Aktionsinstanz zurückgegeben.
    
* **Zerstörter Zustand**: Wenn `InputActionMap` als zerstört markiert ist (`IsDestroyed == true`), bricht die `Evaluate`-Methode sofort ab und gibt `false` zurück.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Eine `InputAction` besitzt einen eindeutigen Namen und einen `InputActionType`.

Je nach Aktionstyp werden die registrierten Bindings unterschiedlich ausgewertet:

### Digitale Aktionen

Für digitale Aktionen wird `EvaluateButton()` ausgeführt.

Alle registrierten `InputBinding`-Instanzen werden nacheinander geprüft. Sobald ein Binding über `IsTriggered(analyzer)` erfolgreich ausgelöst wurde, gilt die gesamte Aktion für den aktuellen Frame als aktiv.

Dabei werden zusätzlich spezialisierte Gesten erkannt:

* `InputActionType.DoublePress` → `IsDoublePressed = true`
    
* `InputActionType.LongPress` → `IsLongPressed = true`
    

Anschließend wird das `Triggered`-Event ausgelöst.

Die Auswertung beendet sich nach dem ersten erfolgreichen Binding.

### Analoge Aktionen

Für `InputActionType.Axis` wird `EvaluateAxis()` verwendet.

Alle registrierten `GamepadAxisBinding`-Instanzen liefern ihren aktuellen Wert über `GetAxis(analyzer)`. Diese Werte werden addiert und anschließend auf `[-1.0, 1.0]` begrenzt.

Danach wird bestimmt, ob die Achse aktiv ist:

```text
abs(value) > 0.001
```

Abhängig vom vorherigen Zustand werden anschließend die entsprechenden Events ausgelöst:

* inactive → active → `AxisStarted`
    
* active → inactive → `AxisStopped`
    
* Wertänderung > `0.001` → `AxisChanged`
    

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion**
    
    * Speichert den Aktionsnamen.
        
    * Speichert den `InputActionType`.
        
2. **Binding-Konfiguration**
    
    * `AddKey()` erstellt ein `KeyCodeBinding`.
        
    * `AddMouse()` erstellt ein `MouseButtonBinding`.
        
    * `AddGamepad()` erstellt ein `GamepadButtonBinding`.
        
    * `AddAxis()` erstellt ein `GamepadAxisBinding`.
        
    * `Add(InputBinding)` kategorisiert automatisch zwischen Button- und Axis-Binding.
        
3. **Frame-Evaluation**
    
    * `Evaluate()` setzt `Consumed` zunächst zurück.
        
    * Je nach `InputActionType` wird Button- oder Axis-Logik ausgeführt.
        
4. **Digitale Auswertung**
    
    * Alle Button-Bindings werden geprüft.
        
    * Das erste ausgelöste Binding aktiviert die Aktion.
        
    * `DoublePress` und `LongPress` werden auf Action-Ebene sichtbar gemacht.
        
    * `Triggered` wird ausgelöst.
        
5. **Analoge Auswertung**
    
    * Alle Axis-Bindings werden summiert.
        
    * Das Ergebnis wird auf `[-1.0, 1.0]` begrenzt.
        
    * Die Aktivität wird über `AxisChangeEpsilon = 0.001` bestimmt.
        
    * `AxisStarted`, `AxisStopped` und `AxisChanged` werden abhängig vom vorherigen Frame-State ausgelöst.
        
6. **Frame-State-Aktualisierung**
    
    * `wasActive` übernimmt den vorherigen `IsActive`-Zustand.
        
    * `IsActive` erhält den neu berechneten Zustand.
        
    * Bei Achsen wird zusätzlich `lastAxisValue` aktualisiert.
        
7. **Consumption**
    
    * `Consume()` markiert die Aktion als konsumiert.
        
    * `ResetConsumption()` gibt sie wieder frei.
        
    * Zu Beginn jeder `Evaluate()`-Ausführung wird `Consumed` automatisch auf `false` gesetzt.
        
8. **Reset**
    
    * `Reset()` entfernt alle Event-Abonnements.
        
    * Die registrierten Bindings und die Action-Konfiguration bleiben erhalten.
        
* **Was darf sie nicht tätigen?**: `InputAction` darf keine Hardwarezustände selbst erfassen oder verwalten. Insbesondere ist sie nicht verantwortlich für:
    
    * Diese Aufgaben liegen bei `InputAnalyzer` und den darunterliegenden Device-Analyzern.
        
    * direkte Kommunikation mit Hardware
        
    * Keyboard-, Mouse- oder Gamepad-State-Tracking
        
    * Frame-Historien der einzelnen physischen Eingaben
        
    * Berechnung von Long-Press- oder Double-Press-Zeitfenstern
        
    * Low-Level-Input-Verarbeitung
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: `InputAction` verarbeitet die von `InputBinding` und `InputAnalyzer` bereitgestellten Informationen für ihre eigene semantische Zustandsbildung.
    
    * Sie stellt anschließend den resultierenden Action-State sowie Events für andere Systeme bereit.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * semantische Repräsentation einer Gameplay-Aktion
        
    * Verwaltung der zugehörigen Bindings
        
    * Trennung von Button- und Axis-Bindings
        
    * Frame-genaue Ermittlung des Action-Zustands
        
    * Erkennung von `JustPressed` und `JustReleased`
        
    * Aggregation von `DoublePress` und `LongPress`
        
    * Aggregation mehrerer analoger Axis-Bindings
        
    * Clampen des aggregierten Axis-Wertes
        
    * Auslösen der Action-Events
        
    * Verwaltung des Consumption-Status
        
    * Verwaltung des vorherigen Frame-Zustands
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * direkte Hardwarekommunikation
        
    * Raw-Input-Erfassung
        
    * Device-State-Management
        
    * zeitliche Analyse einzelner Hardware-Inputs
        
    * Erstellung und Verwaltung der `InputToken`-Struktur
        
    * globale Action-Map-Verwaltung
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Hardware-Tasten und -Achsen.
        
        * `string actionName`
            
        * `InputActionType actionType`
            
        * `KeyCode[]`
            
        * `MouseButton[]`
            
        * `GamepadButton[]`
            
        * `GamepadAxis`
            
        * `InputBinding`
            
        * `InputAnalyzer`
            
    * `InputAnalyzer` als Parameter in `Evaluate()`.
        
* **Output**:
    
    * Status-Properties:
        
        * `IsHeld`
            
        * `JustPressed`
            
        * `JustReleased`
            
        * `IsDoublePressed`
            
        * `IsLongPressed`
            
        * `Consumed`
            
    * Events:
        
        * `Triggered`
            
        * `AxisStarted`
            
        * `AxisStopped`
            
        * `AxisChanged`
            
    * **Collections:**
        
    * `IReadOnlyList<InputBinding> ButtonBindings`
        
    * `IReadOnlyList<GamepadAxisBinding> AxisBindings`
        
* **Datenfluss**: Hardware-Eingaben werden über den `InputAnalyzer` in `Evaluate()` hineingereicht, gegen die registrierten Bindungen abgeglichen und in boolesche Zustände, Flankensignale oder auf den gültigen Wertebereich begrenzte Achsenwerte.

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Es existiert keine explizite Thread-Synchronisierung im Quellcode.
    
Die internen Zustände:

* `wasActive`
    
* `IsActive`
    
* `lastAxisValue`
    
* `Consumed`
    
* `IsDoublePressed`
    
* `IsLongPressed`
    

werden ohne Synchronisation verändert.

Die Klasse ist daher für die sequenzielle Verwendung innerhalb des Input-Evaluierungszyklus vorgesehen.

### ❓ Hat es besondere Performance Regeln?

Die Klasse ist auf eine möglichst günstige Frame-Evaluation ausgelegt.

* `buttonBindings` startet mit einer Kapazität von `4`.
    
* `axisBindings` startet mit einer Kapazität von `2`.
    
* Die Evaluierung verwendet direkte `for`-Schleifen mit gecachtem `Count`.
    
* Button-Bindings werden nach dem ersten erfolgreichen Trigger nicht weiter ausgewertet.
    
* Axis-Bindings werden direkt iteriert und aggregiert.
    
* `AxisChangeEpsilon` verhindert unnötige `AxisChanged`-Events durch minimale Wertänderungen.
    
* Die Binding-Objekte werden bei der Konfiguration erstellt und anschließend wiederverwendet.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

Für die Evaluation muss ein gültiger `InputAnalyzer` bereitgestellt werden.

Darüber hinaus müssen die verwendeten Bindings zuvor korrekt konfiguriert worden sein.

Bei Axis-Aktionen müssen entsprechende `GamepadAxisBinding`-Instanzen vorhanden sein, damit ein sinnvoller Achsenwert ausgewertet werden kann.

### ❓ Welche Garantien bzw. Invarianten gelten?

* `Name` bleibt nach der Konstruktion unverändert.
    
* `Type` bleibt nach der Konstruktion unverändert.
    
* Digitale Bindings werden in `buttonBindings` gespeichert.
    
* `GamepadAxisBinding`-Instanzen werden in `axisBindings` gespeichert.
    
* Aggregierte Axis-Werte werden immer auf `[-1.0, 1.0]` begrenzt.
    
* `JustPressed` und `JustReleased` basieren ausschließlich auf dem vorherigen und aktuellen Action-State.
    
* `IsDoublePressed` und `IsLongPressed` werden pro Button-Evaluation zunächst zurückgesetzt.
    
* `Consumed` wird zu Beginn jeder `Evaluate()`-Ausführung zurückgesetzt.
    
* `Reset()` entfernt ausschließlich Event-Abonnements; Bindings und Konfiguration bleiben erhalten.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

`InputAction` ist Bestandteil des per-frame Input-Cycles:

```text
InputAnalyzer aktualisieren
        ↓
InputAction.Evaluate()
        ↓
Consumed zurücksetzen
        ↓
Button- oder Axis-Evaluation
        ↓
Action-State aktualisieren
        ↓
Events auslösen
        ↓
Consume() optional
```

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie wertet die vom InputAnalyzer bereitgestellten Eingabezustände gegen ihre registrierten Bindings aus.

1. `Consumed` wird zurückgesetzt.
    
2. `InputActionType` entscheidet über Button- oder Axis-Evaluation.
    
3. Die zugehörigen Bindings werden ausgewertet.
    
4. Der neue `IsActive`-Zustand wird bestimmt.
    
5. Der vorherige Zustand wird in `wasActive` übernommen.
    
6. Bei Achsen wird zusätzlich `lastAxisValue` aktualisiert.
    
7. Relevante Events werden ausgelöst.
    

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird die Auswertung nicht pro Frame aufgerufen, verbleiben die Zustandsparameter (`JustPressed`, `JustReleased`, etc.) auf veralteten Werten und Ereignisse werden nicht ausgelöst.

Dann wird der interne Frame-State nicht aktualisiert.

Dadurch bleiben:

* `IsActive`
    
* `wasActive`
    
* `JustPressed`
    
* `JustReleased`
    
* `IsDoublePressed`
    
* `IsLongPressed`
    
* `lastAxisValue`
    

auf ihrem letzten bekannten Evaluierungsstand.

Auch die zugehörigen Events werden nicht ausgelöst.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Der Datenfluss einer `InputAction` kann vereinfacht dargestellt werden als:

```text
[Hardware]
    ↓
[Device Analyzer]
    ↓
[InputAnalyzer]
    ↓
[InputBinding]
    ↓
[InputAction.Evaluate()]
    ↓
┌──────────────────────────────┐
│ Button        │ Axis         │
│ Evaluation    │ Evaluation   │
└───────────────┴──────────────┘
    ↓
[Action State]
    ↓
[Events / Gameplay]
```

Für digitale Aktionen:

```text
InputAnalyzer
    ↓
InputBinding.IsTriggered()
    ↓
InputAction
    ↓
IsActive / JustPressed / JustReleased
    ↓
Triggered
```

Für analoge Aktionen:

```text
InputAnalyzer
    ↓
GamepadAxisBinding.GetAxis()
    ↓
Aggregation
    ↓
Clamp [-1.0, 1.0]
    ↓
Epsilon-Filter
    ↓
AxisStarted / AxisStopped / AxisChanged
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    IInputAction .-> InputAction

    InputAction -->|enthält| InputBinding
    InputAction -->|enthält| GamepadAxisBinding

    InputAction -->|verwendet| InputActionType
    InputAction -->|wertet aus über| InputAnalyzer

    InputBinding -->|spezialisiert| KeyCodeBinding
    InputBinding -->|spezialisiert| MouseButtonBinding
    InputBinding -->|spezialisiert| GamepadButtonBinding

    GamepadAxisBinding -->|liest| InputAnalyzer

    InputAnalyzer --> KeyboardAnalyzer
    InputAnalyzer --> MouseAnalyzer
    InputAnalyzer --> GamepadAnalyzer

    InputAction -->|liefert| ActionState
    InputAction -->|löst aus| Triggered
    InputAction -->|löst aus| AxisStarted
    InputAction -->|löst aus| AxisStopped
    InputAction -->|löst aus| AxisChanged
```

* **Interfaces**:
    
    * `IInputAction`
        
* **Enums**:
    
    * `InputActionType`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
* **Klassen**:
    
    * `InputAction`
        
    * `InputBinding`
        
    * `KeyCodeBinding`
        
    * `MouseButtonBinding`
        
    * `GamepadButtonBinding`
        
    * `GamepadAxisBinding`
        
    * `InputAnalyzer`
        
    * `KeyboardAnalyzer`
        
    * `MouseAnalyzer`
        
    * `GamepadAnalyzer`
        

---
