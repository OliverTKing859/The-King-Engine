---
Datum: 30.07.2026
Siehe auch:
  - "[[InputBackendSubsystem]]"
  - "[[SNInputBackend]]"
  - "[[SNInputConverter]]"
tags:
  - Documentation
  - Infrastructure
  - Input
  - SilkNet
---

# ⌨️ Input Backend Devices & Extensions

Diese Dokumentation beschreibt die Abstraktionen und konkreten Silk.NET-Implementierungen der Eingabegeräte (Hardware-Input-Devices) innerhalb der `TKingEngine`.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions` / `Infrastructure`
    
* **Namespace**: 
    
    * **Schnittstellen**:
        
        * `TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices`
            
        * `TKingEngine.Abstractions.Module.Input.API`
            
    * **Implementierung**:
        
        * `TKingEngine.Infrastructure.Input.API.SilkNet.Devices`
            
        * `TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Keyboard`
            
        * `TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Mouse`
            
        * `TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Gamepad`
            

### ❓ Warum existiert diese Klasse?

* `IInputDevice`: Definiert den einheitlichen Vertrag für alle Hardware-Eingabegeräte (Tastatur, Maus, Gamepad) hinsichtlich Initialisierung, Lifecycle-Management und Weiterleitung von Events an einen `IInputSink`.
    
* `SilkNetInputDevice`: Dient als abstrakte Basisklasse für Silk.NET-basierte Eingabegeräte. Sie kapselt die gemeinsame Registrierungslogik (`TryRegister`, `TryUnregister`), verwaltet den aktiven `IInputSink` und stellt einen einheitlichen Lebenszyklus für alle Silk.NET-Eingabegeräte bereit.
    
* `SilkNetKeyboardDevice`: Stellt die konkrete Anbindung einer Silk.NET-Tastatur dar. Übersetzt native Silk.NET-Key-Events in Engine-Strukturen und leitet Tastendrücke (`KeyDown`, `KeyUp`) an den `IInputSink` weiter.
    
* `SilkNetMouseDevice`: Stellt die konkrete Anbindung einer Silk.NET-Maus dar. Verarbeitet Mausbewegungen, Frame-Deltas, Button-Events und Scrollrad-Eingaben.
    
* `SilkNetGamepadDevice`: Stellt die konkrete Anbindung eines Silk.NET-Gamepads dar. Kombiniert eventbasierte Button-Verarbeitung mit gepolltem Achsen- und Analog-Stick-Streaming und wandelt analogen Trigger-Druck Schwellwert-basiert in digitale Events um.
    
* `IInputMouseDeltaResetControl`: Stellt eine optionale Fähigkeit für Mauseingabegeräte bereit, um Delta-Berechnungen gezielt zurückzusetzen und künstliche Bewegungssprünge (z. B. bei Moduswechseln) zu unterdrücken.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputDevice` .-> `IDisposable`
        
    * `SilkNetInputDevice` .-> `IInputDevice`
        
    * `SilkNetInputDevice` .-> `IDisposable`
        
    * `SilkNetKeyboardDevice` ==> `SilkNetInputDevice`
        
    * `SilkNetMouseDevice` ==> `SilkNetInputDevice`
        
    * `SilkNetGamepadDevice` ==> `SilkNetInputDevice`
        
    * `SilkNetMouseDevice` .-> `IInputMouseDeltaResetControl`
        
* **Klasseneigenschaften**:
    
    * `SilkNetKeyboardDevice`: `sealed`
        
    * `SilkNetMouseDevice`: `sealed`
        
    * `SilkNetGamepadDevice`: `sealed`
        

#### **Schnittstellen-Dokumentationen**

##### `IInputDevice`

* `Name`: `string` (Lesezugriff) – Menschlich lesbarer Bezeichner des Hardware-Geräts.
    
* `IsConnected`: `bool` (Lesezugriff) – Zeigt an, ob das physische oder virtuelle Gerät aktuell verbunden ist.
    
* `Initialize()`: `void` – Bereitet interne Hardware-Handles vor.
    
* `RegisterEvents(IInputSink sink)`: `void` – Verbindet Event-Callbacks mit dem Ziel-Sink.
    
* `UnregisterEvents()`: `void` – Trennt Event-Callbacks vom Sink.
    
* `Poll(IInputSink sink)`: `void` – Führt ein manuelles Status-Polling durch.
    

##### `IInputMouseDeltaResetControl`

* `DeltaPositionReset()`: `void` – Setzt die Delta-Berechnung für den nächsten Frame zurück, um Bewegungssprünge zu verhindern.
    

### ❓ Warum wurde diese Architektur entschieden?

Die Trennung zwischen der abstrakten Schnittstelle (`IInputDevice`) und der spezifischen Implementierung (`SilkNetInputDevice`) entkoppelt das restliche Input-System von der verwendeten Grafik-/Input-Bibliothek (Silk.NET). Die Basisklasse stellt sicher, dass Registrierungsprüfungen einheitlich stattfinden und EventHandler nicht mehrfach gebunden werden.

### ❓ Fehlerverhalten?

* Falls bei `Initialize()` oder `RegisterEvents(...)` kein entsprechendes Gerät (z. B. `keyboard == null` oder `mouse == null`) vorhanden ist, wird die Operation abgebrochen und eine Warnung protokolliert (`logger.Warn`).
    
* Wenn versucht wird, ein Gerät mehrfach an einen Sink zu binden (`TryRegister`), schlägt die Registrierung fehl (`false`), und es wird eine Warnung protokolliert.
    
* Exceptions aus den zugrundeliegenden Silk.NET-Aufrufen werden im Quellcode nicht explizit per `try-catch` gefangen, sondern weitergegeben.
    
* Wird `UnregisterEvents()` aufgerufen, obwohl kein Sink registriert ist, wird der Vorgang sicher abgebrochen und eine Warnung protokolliert.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* `SilkNetInputDevice`: Verwaltet das Feld `isRegistered` und die Referenz auf `sink`. `TryRegister` setzt das Sink und verhindert Mehrfachregistrierungen. `TryUnregister` entfernt das Sink wieder. Bei `Dispose()` wird automatisch `UnregisterEvents()` aufgerufen.
    
* `SilkNetKeyboardDevice`: Empfängt Native-Events über Silk.NET `IKeyboard.KeyDown` und `IKeyboard.KeyUp`. Über den `SilkNetKeyConverter` werden die Key-Codes umgewandelt und an `sink.OnKeyDown(...)` bzw. `sink.OnKeyUp(...)` weitergeleitet.
    
* `SilkNetMouseDevice`: Abonniert `MouseMove`, `MouseDown`, `MouseUp` und `Scroll` der Silk.NET `IMouse`. Berechnet bei Mausbewegungen das relative Bewegungsdelta (`position - lastPosition`). Wird `DeltaPositionReset()` aufgerufen, wird das Flag `skipNextDelta` gesetzt, wodurch beim nächsten Event das Delta auf `(0,0)` erzwungen wird.
    
* `SilkNetGamepadDevice`: Abonniert digitale Button-Events (`ButtonDown`, `ButtonUp`) und konvertiert diese via `SilkNetGamepadConverter`. In der `Poll`-Methode werden die analogen Thumbsticks auf Positionsänderung gegeneinander geprüft (Schwellwert `0.001`) und bei Abweichung via `sink.OnGamepadAxis(...)` gesendet. Ebenfalls werden in `Poll` die analogen Trigger gelesen, als Achsen übermittelt und über `HandleTriggerButton` anhand von `TriggerThreshold` (Standard `0.5f`) in digitale Button-Down/Up-Events für den Sink übersetzt.
    

### ❓ Welche Prozesse führt sie aus?

1. **Initialization**: Prüft die Verfügbarkeit des Hardware-Geräts und führt gerätespezifische Initialisierungsschritte aus (z. B. Initialisierung der Mausposition).
    
2. **Event Registration**: Bindet eigene Handlermethoden an die nativen Silk.NET-Events.
    
3. **Event Dispatching**: Konvertiert native Eingabedaten und leitet sie an den registrierten `IInputSink` weiter.
    
4. **Delta Reset Handling**: Verhindert Fehleingaben bei relativer Mauszeiger-Steuerung.
    
5. **Teardown**: Entkoppelt alle Event-Abos bei `Dispose()`.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie fungiert als Adapter zwischen den Hardware-Events von Silk.NET und dem internen `IInputSink` der Engine.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Lebenszyklus-Verwaltung der nativen Eingabegeräte-Anbindungen.
        
    * Konvertierung von Silk.NET-spezifischen Input-Typen in Engine-interne Datenstrukturen.
        
    * Schutz vor doppelten Event-Registrierungen.
        
    * Korrekte Delta-Berechnung und Unterdrückung von Delta-Spikes bei Mauseingaben.
        
    * Verwaltung gerätespezifischer Laufzeitzustände (z. B. Mausposition, Triggerzustände oder Stickpositionen).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Weiterverarbeitung der Input-Daten innerhalb des `IInputSink`.
        
    * Die Verwaltung mehrerer Tastaturen oder Mäuse zeitgleich (Greift jeweils primär auf das erste Gerät `context.Keyboards[0]` bzw. `context.Mice[0]` bzw. `context.Gamepads[0]` zu).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Native Events von Silk.NET (`Key`, `MouseButton`, `Vector2`, `ScrollWheel`, `Button`, `Thumbstick`, `Trigger`).
        
    * Instanz von `IInputSink` über `RegisterEvents` / `Poll`.
          
    * Konfigurationswert `TriggerThreshold` (`double`) bei Gamepads.
        
    * Silk.NET-Geräteinstanzen (`IKeyboard`, `IMouse`, `IGamepad`).
        
* **Output**:
    
    * Weitergeleitete Methodenaufrufe an `IInputSink` (`OnKeyDown`, `OnKeyUp`, `OnMouseMove`, `OnMouseButtonDown`, `OnMouseButtonUp`, `OnScroll`, `OnGamepadButtonDown`, `OnGamepadButtonUp`, `OnGamepadAxis`).
        
* **Datenfluss**: Native Silk.NET Hardware-Events & Polling-Daten ➔ Konvertierung via Converter-Klassen ➔ Aufruf der entsprechenden Methoden auf der `IInputSink`-Instanz.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht Thread-Safe. Alle Methoden werden für den Aufruf auf dem Hauptthread erwartet. Eine gleichzeitige Verwendung aus mehreren Threads wird nicht unterstützt.
    

### ❓ Hat es besondere Performance Regeln?

* `Poll(IInputSink sink)` ist für `SilkNetKeyboardDevice` und `SilkNetMouseDevice` leer gelassen, da beide Klassen vollständig eventbasiert arbeiten und unnötiges Polling vermeiden.
    
* `SilkNetGamepadDevice.Poll(IInputSink sink)` prüft Thumbstick-Änderungen auf eine Differenz von mehr als `0.001`, um redundante Event-Aufrufe ohne Bewegung zu vermeiden.
      

### ❓ Gibt es bestimmte Vorraussetzungen?

* Ein gültiger `IInputContext` von Silk.NET muss beim Erstellen der konkreten Geräte-Klassen übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Keine Mehrfachregistrierung desselben Sinks durch den Schutz in `TryRegister`.
    
* **Garantie**: Vermeidung von Speicherlecks durch Entkopplung aller Native-Events bei `Dispose()`.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klassen implementieren die Lebenszyklus-Phasen gemäß der `IInputDevice`-Spezifikation:

1. `Initialize`
    
2. `RegisterEvents`
    
3. `Poll` *(Aktiv genutzt bei `SilkNetGamepadDevice`; Nicht genutzt bei Keyboard/Mouse)*
    
4. `UnregisterEvents`
    
5. `Dispose`
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt die operative Verbindung zwischen der zugrundeliegenden Input-Hardware und der Engine her, speichert temporäre Zustände (wie die vorherige Mausposition oder analoge Stick-Zustände) und löst diese beim Teardown sauber auf.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Werden `RegisterEvents` nicht aufgerufen, empfängt die Engine keine Eingaben. Wird `Poll` beim Gamepad nicht pro Frame ausgeführt, werden keine Thumbstick-Achsen und Trigger-Veränderungen verarbeitet. Wird `UnregisterEvents` oder `Dispose` ausgelassen, verbleiben dangling Callbacks auf den nativen Silk.NET-Events, was zu Speicherlecks oder Unerwartetem Verhalten führen kann.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Hardware (Silk.NET) ➔ `SilkNetKeyboardDevice` / `SilkNetMouseDevice` / `SilkNetGamepadDevice` ➔ `Converter` / `TriggerThreshold` ➔ `IInputSink`

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    IInputDevice .-> IDisposable
    IInputMouseDeltaResetControl

    SilkNetInputDevice .-> IInputDevice
    SilkNetInputDevice .-> IDisposable
    
    SilkNetKeyboardDevice ==> SilkNetInputDevice
    SilkNetMouseDevice ==> SilkNetInputDevice
    SilkNetGamepadDevice ==> SilkNetInputDevice
    SilkNetMouseDevice .-> IInputMouseDeltaResetControl

    SilkNetKeyboardDevice -->|nutzt| SilkNetKeyConverter
    SilkNetMouseDevice -->|nutzt| SilkNetMouseConverter
    SilkNetGamepadDevice -->|nutzt| SilkNetGamepadConverter

    SilkNetKeyboardDevice -->|sendet Events an| IInputSink
    SilkNetMouseDevice -->|sendet Events an| IInputSink
    SilkNetGamepadDevice -->|sendet Events & Polling-Daten an| IInputSink
```

* **Interfaces**:
    
    * `IInputDevice`
        
    * `IInputMouseDeltaResetControl`
        
    * `IInputSink`
        
    * `IDisposable`
        
* **Klassen**:
    
    * `SilkNetInputDevice`
        
    * `SilkNetKeyboardDevice`
        
    * `SilkNetMouseDevice`
        
    * `SilkNetGamepadDevice`

---
