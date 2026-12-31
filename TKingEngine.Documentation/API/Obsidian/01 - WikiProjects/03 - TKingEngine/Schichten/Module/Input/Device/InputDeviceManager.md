---
Datum: 15.08.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputChord]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
Tags:
  - Documentation
  - Module
  - Input
  - Device
  - Hardware
---

# 🎮 InputDeviceManager & IInputDeviceManager

Die Klasse `InputDeviceManager` und das zugehörige Interface `IInputDeviceManager` bilden die Abstraktions- und Verwaltungsschicht für physische Eingabegeräte (Keyboards, Mäuse, Gamepads) innerhalb des Input-Moduls der Engine. Sie isolieren plattform- und backend-spezifische Hardware-Details vom verarbeitenden Input-System.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Interfaces & Klassen**: `TKingEngine.Modules.Input.Device`
        
    * **Device Enums**: `TKingEngine.Modules.Device.Type`
        
* **Verwendete Abstraktionen**: `IInputDeviceManager`, `IDisposable`
    

### ❓ Warum existiert diese Klasse?

Der `InputDeviceManager` koordiniert den gesamten Lebenszyklus aller im System verfügbaren Eingabegeräte (`IInputDeviceCycle`). Er fungiert als interne Schnittstelle (Boundary) zwischen den Backend-Implementierungen der Hardware und der Engine-Input-Pipeline. Dadurch muss der Input-Runtime-Code keine Plattform-Spezifika kennen, um Geräte zu initialisieren, kontinuierlich abzufragen (Polling) oder Ressourcen freizugeben.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputDeviceManager` – *Hauptvertrag für Lifecycle-Verwaltung, Registrierung und Polling von Eingabegeräten.*
        
    * `IDisposable` – *Standard-C#-Schnittstelle zur kontrollierten Ressourcenfreigabe.*
        
* **Klassenabhängigkeiten**:
    
    * `IInputDeviceCycle` – *Abstraktion für einzelne Hardware-Geräte (Lifecycle-Verarbeitung und Event-Registrierung).*
        
    * `IInputState` – *Zustandscontainer, an den die Geräte ihre Input-Events binden und Zustandswerte übergeben.*
        
    * `IMouseDeltaReset` – *Optionale Schnittstelle für Hardware-/Backend-spezifische Resets von Mauseingabe-Deltas.*
        
    * `ILogger` – *Injiiziertes Logging-System für Lebenszyklus-Diagnose und Fehlermeldungen.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Kapselung innerhalb des Moduls/Assemblies).
        

#### **Schnittstellen-Dokumentationen**

##### `IInputDeviceManager`
Definiert Methoden zum Anhängen von Hardware-Geräten (`AttachDevices`), Anbinden spezieller Steuerelemente (`AttachDeltaControl`), zur Lebenszyklus-Initialisierung (`Initialize`), zum kontinuierlichen Abfragen (`Poll`) und zum Freigeben von Ressourcen (`Dispose`).

##### `InputDeviceType` (Enum)
Kategorisiert physische Eingabegeräte zur Signalverarbeitung innerhalb der Engine:

* `Keyboard` (⌨️ Tastatur)
    
* `Mouse` (🖱️ Maus/Zeigegerät)
    
* `Gamepad` (🎮 Gamepad/Controller)
    

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur verwendet das **Bridge- und Lifecycle-Management-Muster**:

* **Hardware-Entkopplung:** Die eigentliche Ansteuerung der Hardware erfolgt in separaten Backend-Modulen. Die Engine verwendet nur den abstrakten Lifecycle-Vertrag (`IInputDeviceCycle`).
    
* **Sicherheits- & Zustandsschutz:** Geräte sowie Steuerelemente für Maus-Resets können **nur vor** der Initialisierung angehängt werden. Eine Änderung zur Laufzeit ist gesperrt, um undefiniertes Verhalten während des Polling-Zyklus zu vermeiden.
    
* **Automatische Sprung-Logik (Auto-Detection):** Beim Anbinden von Geräten erkennt die Klasse automatisch, ob eines der Geräte zusätzlich `IMouseDeltaReset` implementiert, und verknüpft dieses nahtlos als `deltaControl`.
    

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Ein Aufruf mit `logger = null` wirft eine `ArgumentNullException`.
    
* **Null-Prüfung bei Argumenten:** Die Methoden `Initialize`, `AttachDevices` und `Poll` werfen bei Übergabe von `null` für Argumente wie `state` oder `deviceCycle` eine `ArgumentNullException`.
    
* **Zugriff auf verworfene Instanz:** Wird eine Methode nach dem Aufruf von `Dispose()` aufgerufen, wirft die Klasse eine `ObjectDisposedException`.
    
* **Sicherung der Initialisierungsreihenfolge:**
    
    * Aufrufen von `Initialize()`, wenn bereits initialisiert wurde, wirft eine `InvalidOperationException`.
        
    * Das Ausführen von `AttachDevices()` oder `AttachDeltaControl()` **nach** bereits erfolgter Initialisierung wirft eine `InvalidOperationException`.
        
* **Fehlertolerantes Dispose:** Tritt beim Ausführen von `.Dispose()` auf einem einzelnen `IInputDeviceCycle` eine Exception auf, wird diese über das `ILogger`-System erfasst, bricht jedoch die Zerstörung anderer angehängter Geräte nicht ab.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `InputDeviceManager` verwaltet eine interne schreibgeschützte Liste von `IInputDeviceCycle`-Instanzen (`devices`). Beim Aufruf von `Initialize()` werden alle angehängten Geräte initialisiert und an das zentrale `IInputState`-Objekt gebunden. Während des Frame-Updates ruft die Engine `Poll()` auf, wodurch der Manager sequentiell alle Geräte anweist, ihren aktuellen Hardware-Status auszulesen.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Injiziert das `ILogger`-System.
    
2. **Device- und Delta-Attachment:**
    
    * Nimmt die Liste der Eingabegeräte entgegen.
        
    * Scannt die Geräte via LINQ (`OfType<IMouseDeltaReset>()`) auf Vorhandensein einer `IMouseDeltaReset`-Implementierung und verknüpft diese bei Erfolg automatisch.
        
3. **Initialisierung (`Initialize`):**
    
    * Prüft den Status (Dispose / Initialized).
        
    * Verwarnt über den Logger, falls keine Geräte angehängt wurden (`devices.Count == 0`).
        
    * Iteriert über alle Geräte, ruft `Initialize()` auf und registriert Events am `IInputState`.
        
4. **Polling (`Poll`):**
    
    * Bricht frühzeitig ab, wenn die Klasse nicht initialisiert ist oder keine Geräte vorhanden sind.
        
    * Iteriert durch alle angehängten Geräte und führt deren `Poll()`-Methode aus.
        
5. **Entsorgung (`Dispose`):**
    
    * Iteriert durch alle Geräte und ruft isoliert in `try-catch`-Blöcken deren `Dispose()` auf.
        
     * Der Initialisierungsstatus wird zurückgesetzt.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Besitz und Lebenszyklus-Steuerung aller angeschlossenen Eingabegeräte.
        
    * Korrekte Einhaltung der Initialisierungs-Reihenfolge.
        
    * Weiterleitung des `IInputState` an Hardware-Geräte zur Event-Registrierung.
        
    * Ausführung des pro Frame notwendigen Gerät-Pollings.
        
    * Sichere Freigabe aller Geräte-Ressourcen im Fehler- oder Beendigungsfall.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Konkrete Auswertung von Tasten- und Achsenbelegungen (Aufgabe von `InputRegistry` / `InputActionMap`).
        
    * Direkte Abfrage von Low-Level-OS-Input-Signalen (Aufgabe der `IInputDeviceCycle`-Implementierungen).
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* Die Lifecycle-Methoden (`Initialize`, `Poll`, `Dispose`) müssen strikt auf dem Haupt- bzw. Render-/Input-Thread der Engine ausgeführt werden.
    

### ❓ Hat es besondere Performance Regeln?

* Das Polling verwendet einfache `for`-Schleifen anstelle von Foreach-Iteratoren, um Speicher-Allokationen (GC Allocations) in der Haupt-Updateschleife zu vermeiden.
    
* Früher Abbruch (Early Exit) in `Poll()`, falls keine Geräte registriert sind.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Invarianten**:
    
    * Ein Austausch von Geräten oder Delta-Controls ist nach erfolgter Initialisierung ausgeschlossen (`initialized == true` sperrt Konfigurationsänderungen).
        
    * Nach dem Aufruf von `Dispose()` schlägt jeder operative Methodenaufruf mit einer `ObjectDisposedException` fehl.
        

---

## 🩷 Cycle

```mermaid
stateDiagram-v2
    
    [*] --> Uninitialized: Construction
    
    Uninitialized --> DevicesAttached: AttachDevices()
    DevicesAttached --> Initialized: Initialize(IInputState)
    Uninitialized --> Initialized: Initialize(IInputState) / No Devices
    
    state Initialized {
        [*] --> Idle
        Idle --> Polling: Poll()
        Polling --> Idle
    }
    
    Initialized --> Disposed: Dispose()
    Uninitialized --> Disposed: Dispose()
```

### ❓ Aufgabe im Cycle

* **Start Phase:** Registrierung der Hardware-Geräte (`AttachDevices`), Verknüpfung mit dem Zustandsspeicher (`Initialize`).
    
* **Frame Cycle:** Ausführen von `Poll()` in jedem Frame zur Aktualisierung der Rohdaten.
    
* **Shutdown Phase:** Abmeldung aller Events und Zerstörung der Instanzen via `Dispose()`.
    

---

## 📂 Verweise & Verbindungen

```mermaid
classDiagram
    
    class IInputDeviceManager {
        <<interface>>
    }
    
    class InputDeviceManager
    
    class IInputDeviceCycle {
        <<interface>>
    }
    
    class IInputState {
        <<interface>>
    }
    
    class IMouseDeltaReset {
        <<interface>>
    }
    
    class ILogger {
        <<interface>>
    }
    
    IInputDeviceManager <|.. InputDeviceManager
    
    InputDeviceManager --> IInputDeviceCycle : verwaltet N
    InputDeviceManager --> IInputState : registriert an
    InputDeviceManager ..> IMouseDeltaReset : referenziert optional
    InputDeviceManager --> ILogger : nutzt
```

* **Interfaces**:
    
    * `IInputDeviceManager`
        
    * `IInputDeviceCycle`
        
    * `IInputState`
        
    * `IMouseDeltaReset`
        
    * `ILogger`
        
* **Enums**:
    
    * `InputDeviceType`
        
* **Klassen**:
    
    * `InputDeviceManager`
        

---
