---
Datum: 29.08.2026
Siehe auch:
  - "[[SNInputDevice]]"
  - "[[SNKeyboardDevice]]"
  - "[[SNMouseDevice]]"
  - "[[InputBackendSubsystem]]"
  - "[[SNInputBackend]]"
  - "[[SNInputConverter]]"
tags:
  - Documentation
  - Infrastructure
  - Input
  - SilkNet
  - Device
  - Gamepad
---

# 🎮 SilkNetGamepadDevice

Die Klasse `SilkNetGamepadDevice` ist eine gerätespezifische Eingabekomponente der Engine-Infrastruktur. Sie kapselt die native Silk.NET `IGamepad`-Schnittstelle, konvertiert digitale Maustasten- und Analogeingaben (Thumbsticks sowie Trigger) in einheitliche Engine-Signale und leitet diese an ein registriertes `IInputSink` weiter.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure.Input.API.SilkNet`
    
* **Namespace**:
    
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Gamepad`
        
* **Verwendete Abstraktionen**:
    
    * `SilkNetInputDevice` (Basisklasse)
        
    * `IInputSink` (Ziel-Schnittstelle für Events & Achsen)
        
    * `IInputContext` & `IGamepad` (Silk.NET Abstraktionen)
        

### ❓ Warum existiert diese Klasse?

Die Klasse verbindet ein natives Gamepad des Backend-Systems (Silk.NET) mit dem abstrakten Eingabesystem der Engine. Da Gamepads sowohl digitale Signale (Tasten) als auch kontinuierliche analoge Signale (Sticks, Triggertasten) liefern, kombiniert die Klasse ereignisbasierte Verarbeitung mit pro Frame durchgeführter Abfrage (`Poll()`).

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `SilkNetInputDevice` – _Abstrakte Basisklasse, von der `SilkNetGamepadDevice` erbt._
        
    * `SilkNetGamepadConverter` – _Statische Hilfsklasse zur Umwandlung nativer Silk.NET-Gamepad-Tastennamen in Engine-`GamepadButton`-Codes._
        
    * `IInputContext` – _Silk.NET-Eingabekontext zum Abrufen der ersten verfügbaren `IGamepad`-Instanz._
        
    * `IGamepad` – _Silk.NET-Schnittstelle des physischen/virtuellen Gamepads._
        
* **Verträge / Schnittstellen**:
    
    * `IInputSink` – _Schnittstelle zur Weitergabe konvertierter Ereignisse (`OnGamepadButtonDown`, `OnGamepadButtonUp`, `OnGamepadAxis`)._
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht weitervererbt werden).
        
    * `internal` (Nur innerhalb des Assemblies/Infrastrukturmoduls sichtbar).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur verwendet einen hybriden Ansatz aus Event-Driven Processing und Frame-Polling.

* **Gründe für das Design:**
    
    * **Hybride Eingabeverarbeitung:** Digitale Tasten werden direkt über native Events (`ButtonDown`/`ButtonUp`) weitergeleitet. Analoge Achsen (Thumbsticks, Trigger) ändern sich hingegen kontinuierlich und werden performant im `Poll()` ausgewertet.
        
    * **Schwellenwert-Mapping für Trigger:** Analoge Trigger liefern kontinuierliche Druckwerte. Über die Eigenschaft `TriggerThreshold` werden diese zusätzlich in digitale Button-Down/Up-Events umgewandelt, damit Trigger wie reguläre Knöpfe für Gameplay-Aktionen genutzt werden können.
        
    * **Achsendelta-Filtering:** Achsenwerte der Thumbsticks werden erst dann an das `IInputSink` übertragen, wenn sich ihr Wert signifikant verändert hat (`> 0.001`), um die Signal-Flut zu minimieren.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn `context` `null` ist, wird eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(context)`).
    
* **Fehlendes Gamepad:** Wenn kein Gamepad angeschlossen ist (`context.Gamepads.Count == 0`), bleibt `gamepad` auf `null`. `Initialize()`, `RegisterEvents()` und `Poll()` brechen ohne Fehler mit entsprechenden Log-Warnungen oder frühzeitigen Returns ab.
    
* **Konvertierungsfehler:** Wenn `SilkNetGamepadConverter.TryConvert` einen Tastennamen nicht auflösen kann, wird das Ereignis ignoriert.
    
* **Fehlender Sink:** Ist `sink` `null`, bricht die Verarbeitung in `Poll()`, `OnButtonDown` und `OnButtonUp` ohne Exception ab.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Beim Erzeugen greift die Klasse auf das erste verfügbare Gamepad des `IInputContext` zu. Nach der Event-Registrierung (`RegisterEvents`) abonniert sie `ButtonDown` und `ButtonUp` am nativer Gamepad-Handle. In jedem Frame wird die Methode `Poll()` aufgerufen, liest die aktuellen Achsenwerte der Thumbsticks sowie der Trigger ab, vergleicht sie mit gecachten Zustandswerten und sendet Änderungen an `IInputSink`.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Entnimmt `context.Gamepads[0]` (falls vorhanden) und speichert es in `gamepad`.
    
2. **Initialisierung (`Initialize`):** Loggt den Verbindungsstatus des Geräts.
    
3. **Event-Registrierung (`RegisterEvents`):** Abonnieren von `ButtonDown` und `ButtonUp` am Silk.NET `IGamepad`.
    
4. **Event-Abmeldung (`UnregisterEvents`):** Trennt die Verbindungen der nativen Gamepad-Events.
    
5. **Frame Polling (`Poll`):**
    
    * **Analog Sticks:** Prüft Änderungen der X/Y-Positionen von `LeftStick` und `RightStick` mit einer Schwelle von `0.001` gegenüber den Caches (`lastLX`, `lastLY`, `lastRX`, `lastRY`).
        
    * **Analog Trigger:** Sendet kontinuierliche Druckwerte für `LeftTrigger` und `RightTrigger` an das `IInputSink`.
        
    * **Digital Trigger Mapping:** Ruft `HandleTriggerButton` auf, um den analogen Druckwert gegen `TriggerThreshold` (Standard: `0.5f`) zu prüfen und bei Zustandswechseln digitale Button-Events (`OnGamepadButtonDown`/`Up`) auszulösen.
        
6. **Digitale Button-Events (`OnButtonDown`, `OnButtonUp`):** Wandelt den Namen des Knopfs über `SilkNetGamepadConverter` um und leitet das Event weiter.
    
* **Was darf sie nicht tätigen?**: Sie führt keine Rekonfiguration von Achsen-Belegungen durch und verwaltet nicht mehr als ein Gamepad-Gerät gleichzeitig.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie übernimmt die Aufbereitung, Hysterese- und Schwellenwert-Transformation nativer Daten für das geräteunabhängige `IInputSink`.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Kapselung des nativer `IGamepad`-Handles (`Name`, `IsConnected`).
        
    * Registrierung und Abmeldung digitaler Tastenevents.
        
    * Polling von Analog-Achsen (Thumbsticks und Trigger).
        
    * Umwandlung von analoger Trigger-Tiefe in digitale Button-Signale über `TriggerThreshold`.
        
    * Weitergabe aller aufbereiteten Daten an `IInputSink`.
        
* **Ausdrücklich nicht verantwortlich for**:
    
    * Die Verwaltung mehrerer Gamepads zeitgleich (beschränkt auf den ersten Controller).
        
    * Die direkte Deadzone-Berechnung von Analogsticks (überlässt Roheingaben abzüglich des Rausch-Schwellenwerts `0.001` der Engine).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IInputContext` und `ILogger` über den Konstruktor.
        
    * Konfigurierbarer Schwellenwert `TriggerThreshold` (`double`, Default `0.5f`).
        
    * Native Silk.NET-Events: `ButtonDown`, `ButtonUp` (`IGamepad`, `Button`).
        
    * Native Achsenwerte via Polling: `gamepad.Thumbsticks`, `gamepad.Triggers`.
        
* **Output**:
    
    * Eigenschaften `Name` (`string`), `IsConnected` (`bool`).
        
    * Engine-Gamepad-Events an `IInputSink`:
        
        * `OnGamepadButtonDown(GamepadButton button)`
            
        * `OnGamepadButtonUp(GamepadButton button)`
            
        * `OnGamepadAxis(GamepadAxis axis, float value)`
            

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Gamepad-Events und Achsen-Polling (`Poll()`) werden deterministisch auf dem Windowing-/Update-Thread der Engine ausgeführt.
    

### ❓ Hat es besondere Performance Regeln?

* Achsen-Updates werden nur bei Übersteigen einer Änderungsdifferenz von `0.001` abgesendet, um unnötige Aufrufe der Sink-Methoden in jedem Frame zu verhindern.
    
* In `Poll()` werden Zuweisungen ohne heap-allokierende Objekte direkt auf primitiven Datentypen (`float`/`double`) durchgeführt.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Ein valider `IInputContext` muss übergeben werden.
    
* `RegisterEvents(sink)` muss mit einer gültigen `IInputSink`-Instanz aufgerufen werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Solange `IsConnected` `true` meldet, ist `gamepad` ungleich `null`.
    
* **Invarianten**: Der digitale Zustand eines Triggers (`leftTriggerPressed`, `rightTriggerPressed`) wechselt exakt dann, wenn `TriggerThreshold` bei analoger Betätigung über- oder unterschritten wird.
    

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. Instanziierung (`Constructor`)
    
2. Initialisierung (`Initialize()`)
    
3. Event-Registrierung (`RegisterEvents(sink)`)
    
4. Kontinuierlicher Frame-Loop (`Poll()`)
    
5. Event-Abmeldung (`UnregisterEvents()`)
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie sorgt während der gesamten Laufzeit des Eingabesystems für ein unterbrechungsfreies Streaming und Mappen der Controller-Zustände an die Engine.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Poll()` nicht pro Frame aufgerufen wird, bleiben analoge Stick-Bewegungen sowie Trigger-Eingaben wirkungslos, da diese nicht über native Silk.NET-Events, sondern ausschließlich über Polling erfasst werden.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

```mermaid
graph LR
    NativeEvent[Silk.NET Button Event] -->|ButtonDown / ButtonUp| Device[SilkNetGamepadDevice]
    NativePoll[Silk.NET Polling] -->|Thumbsticks / Triggers| Device
    
    subgraph Signal-Aufbereitung
        Device -->|Button Name| Converter[SilkNetGamepadConverter]
        Device -->|Analog Triggers vs TriggerThreshold| TriggerCheck[HandleTriggerButton]
        Device -->|Stick Delta > 0.001| AxisCheck[Cache Comparison]
    end
    
    Converter -->|GamepadButton| Sink[IInputSink]
    TriggerCheck -->|GamepadButton Down/Up| Sink
    AxisCheck -->|GamepadAxis & Value| Sink
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```
classDiagram
    
    class SilkNetInputDevice {
        <<abstract>>
        #ILogger logger
        #IInputSink sink
        +TryRegister(sink) bool
        +TryUnregister() bool
        +Poll()*
    }
    
    class SilkNetGamepadDevice {
        -IGamepad gamepad
        -bool leftTriggerPressed
        -bool rightTriggerPressed
        -double lastLX
        -double lastLY
        -double lastRX
        -double lastRY
        +double TriggerThreshold
        +Name string
        +IsConnected bool
        +Initialize()
        +RegisterEvents(sink)
        +UnregisterEvents()
        +Poll()
        -HandleTriggerButton(value, previousState, button, sink)
        -OnButtonDown(gamepad, button)
        -OnButtonUp(gamepad, button)
    }
    
    class SilkNetGamepadConverter {
        <<static>>
        +TryConvert(buttonName, out buttonCode) bool
    }
    
    class IInputSink {
        <<interface>>
        +OnGamepadButtonDown(button)
        +OnGamepadButtonUp(button)
        +OnGamepadAxis(axis, value)
    }
    
    class IInputContext {
        <<interface>>
        +Gamepads IReadOnlyList~IGamepad~
    }
    
    SilkNetInputDevice <|-- SilkNetGamepadDevice
    SilkNetGamepadDevice ..> SilkNetGamepadConverter : nutzt
    SilkNetGamepadDevice ..> IInputSink : leitet Events & Achsen an
    SilkNetGamepadDevice ..> IInputContext : bezieht Gamepad von
```

* **Interfaces**:
    
    * `IInputSink`
        
    * `IInputContext`
        
    * `IGamepad`
        
* **Enums**:
    
    * `GamepadButton`
        
    * `GamepadAxis`
        
* **Klassen**:
    
    * `SilkNetGamepadDevice`
        
    * `SilkNetInputDevice`
        
    * `SilkNetGamepadConverter`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        
    * `Silk.NET.Input`
        

---
