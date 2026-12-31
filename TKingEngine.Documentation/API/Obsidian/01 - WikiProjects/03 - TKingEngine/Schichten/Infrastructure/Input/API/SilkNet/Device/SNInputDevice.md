---
Datum: 30.07.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[SNKeyboardDevice]]"
  - "[[SNMouseDevice]]"
  - "[[SNGamepadDevice]]"
  - "[[InputBackendSubsystem]]"
  - "[[SNInputBackend]]"
  - "[[SNInputConverter]]"
tags:
  - Documentation
  - Infrastructure
  - Input
  - SilkNet
  - Device
---

# 🏭 SilkNetInputDeviceFactory & SilkNetInputDevice

Die Klassen `SilkNetInputDeviceFactory` und `SilkNetInputDevice` bilden die zentrale Erzeugungs- und Basis-Infrastruktur für konkrete Silk.NET-Eingabegeräte (Tastatur, Maus, Gamepad) innerhalb des Input-Subsystems. Während die Factory für die konfigurierte Instanziierung zuständig ist, stellt die abstrakte Basisklasse `SilkNetInputDevice` gemeinsame Lifecycle- und Sink-Registrierungsmechanismen bereit.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure.Input`
    
* **Namespace**: `TKingEngine.Infrastructure.Input.API.SilkNet.Devices`
    
* **Klassen**: 
    
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Devices.SilkNetInputDeviceFactory`
        
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Devices.SilkNetInputDevice`
        
* **Verwendete Abstraktionen**:
        
    * `TKingEngine.Internal.Input.Backend.Device.IInputDeviceCycle`
        
    * `TKingEngine.Internal.Input.Sink.IInputSink`
        
    * `TKingEngine.API.Infrastructure.Logger.ILogger`
        
    * `System.IDisposable`
        

### ❓ Warum existiert diese Klasse?

* **`SilkNetInputDeviceFactory`**: Kapselt die Erzeugung konkreter Silk.NET-Eingabegeräte (`SilkNetKeyboardDevice`, `SilkNetMouseDevice`, `SilkNetGamepadDevice`) basierend auf den Konfigurationsschaltern eines `SilkNetInputContext`. Sie verhindert, dass Konsumenten die konkreten Gerätetypen manuell instanziieren müssen.
    
* **`SilkNetInputDevice`**: Dient als abstrakte Basisklasse, die doppelten Code für die Bindung/Registrierung von `IInputSink`-Instanzen, das Lifecycle-Cleanup sowie die Diagnose-Logging-Infrastruktur für alle gerätespezifischen Silk.NET-Implementierungen zentralisiert.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `SilkNetInputDevice` implementiert:
        
        * `IInputDeviceCycle` – *Standard-Vertrag für den Lifecycle (Initialize, RegisterEvents, UnregisterEvents, Poll) von Eingabegeräten.*
            
        * `IDisposable` – *Vertrag für die Freigabe von Ressourcen und Event-Entkopplungen.*
            
* **Klasseneigenschaften**:
    
    * `SilkNetInputDeviceFactory`: `sealed internal` (Kann nicht vererbt werden, nur innerhalb des Moduls sichtbar).
        
    * `SilkNetInputDevice`: `abstract internal` (Kann nicht direkt instanziiert werden, dient als Basisklasse).
        

#### **Sub-Klassenabhängigkeiten**

Konkrete Ableitungen von `SilkNetInputDevice` (erzeugt durch die Factory):

* `SilkNetKeyboardDevice`
    
* `SilkNetMouseDevice`
    
* `SilkNetGamepadDevice`
    

### ❓ Warum wurde diese Architektur entschieden?

* **Gründe für das Design**:
    
    * **Factory-Muster**: Entkoppelt die Initialisierung der Pipeline von konkreten Gerätetypen. Geräte werden strikt nach Konfiguration (`EnableKeyboard`, `EnableMouse`, `EnableGamepad`) erzeugt.
        
    * **Template-Method / Basisklassen-Design**: Das Verwalten von Registrierungszuständen (`isRegistered`) und Sinks (`sink`) in einer Basisklasse verhindert Fehler durch doppelte Event-Registrierungen in den konkreten Sub-Klassen.
        

### ❓ Fehlerverhalten?

* **Null-Prüfungen**:
    
    * Konstruktoren werfen eine `ArgumentNullException`, wenn `logger` `null` ist (`ArgumentNullException.ThrowIfNull(logger)`).
        
    * `CreateDevices` wirft eine `ArgumentNullException`, wenn `context` `null` ist.
        
    * `TryRegister` wirft eine `ArgumentNullException`, wenn der übergebene `sink` `null` ist.
        
* **Doppelte Registrierung**:
    
    * Wenn `TryRegister` aufgerufen wird, während bereits ein Sink registriert ist, wird eine Warnung protokolliert (`logger.Warn`) und die Methode gibt ohne Exception `false` zurück.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die `SilkNetInputDeviceFactory` liest bei Aufruf von `CreateDevices` die Eigenschafts-Flags von `context.Config` aus. Für jedes aktivierte Gerät wird eine konkrete Instanz (`SilkNetKeyboardDevice`, `SilkNetMouseDevice`, oder `SilkNetGamepadDevice`) erzeugt und in einer schreibgeschützten Liste zurückgegeben.

Die von `SilkNetInputDevice` abgeleiteten Klassen nutzen `TryRegister` und `TryUnregister`, um eine `IInputSink`-Instanz sicher an den geschützten `sink`-Member zu binden bzw. zu trennen. Beim Löschen (`Dispose`) wird automatisch `UnregisterEvents` ausgeführt.

### ❓ Welche Prozesse führt sie aus?

1. **Device Creation Process (`SilkNetInputDeviceFactory`)**:
    
    * Prüft `context.Config.EnableKeyboard` $\rightarrow$ Instanziiert `SilkNetKeyboardDevice`.
        
    * Prüft `context.Config.EnableMouse` $\rightarrow$ Instanziiert `SilkNetMouseDevice`.
        
    * Prüft `context.Config.EnableGamepad` $\rightarrow$ Instanziiert `SilkNetGamepadDevice`.
        
    * Gibt die erstelle Liste als `IReadOnlyList<IInputDeviceCycle>` zurück.
        
2. **Sink Binding Process (`SilkNetInputDevice`)**:
    
    * `TryRegister(sink)`: Prüft `isRegistered`. Wenn `false`, setzt `this.sink = sink` sowie `isRegistered = true`.
        
    * `TryUnregister()`: Setzt `isRegistered = false` und `sink = null`.
        
3. **Disposal Process (`SilkNetInputDevice`)**:
    
    * Ruf `UnregisterEvents()` auf, um sicherzustellen, dass eventuelle Betriebssystem-/Library-Subscriptions getrennt werden.
        
* **Was darf sie nicht tätigen?**:
    
    * `SilkNetInputDeviceFactory` darf keine Gerätetypen erzeugen, die in der Konfiguration deaktiviert sind, und übernimmt kein Polling oder Event-Management.
        
    * `SilkNetInputDevice` darf doppelte Sink-Registrierungen nicht durchwinken.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellen Erzeugungs- und Basisdienstleistungen für das gesamte Input-Subsystem und dessen Geräte-Lifecycle bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Konfigurationsbasierte Instanziierung von Silk.NET-Eingabegeräten (`SilkNetInputDeviceFactory`).
        
    * Sichere Zustandshaltung bezüglich der Bindung von `IInputSink`-Instanzen (`SilkNetInputDevice`).
        
    * Auslösen des Unregister-Lifecycles bei Zerstörung (`Dispose`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete gerätespezifische Event-Abwicklung oder Polling-Logik (obliegt den abgeleiteten Klassen).
        
    * Die Speicherungslogik der verarbeiteten Inputs (obliegt dem `IInputSink`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` via Konstruktor.
        
    * `SilkNetInputContext context` an `CreateDevices`.
        
    * `IInputSink sink` an `TryRegister` / `RegisterEvents`.
        
* **Output**:
    
    * `IReadOnlyList<IInputDeviceCycle>` von `CreateDevices`.
        
    * Diagnostics-Log-Einträge via `ILogger`.
        
* **Datenfluss**: Konfiguration $\rightarrow$ `SilkNetInputDeviceFactory` $\rightarrow$ Geräte-Instanzen $\rightarrow$ Sink-Registrierung via `SilkNetInputDevice` $\rightarrow$ Input-Event-Pipeline.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Erzeugung und Registrierung von Eingabegeräten finden im Engine-Lifecycle deterministisch auf dem Haupt-/Initialization-Thread statt. Es sind keine internen Lock-Mechanismen vorhanden.
    

### ❓ Hat es besondere Performance Regeln?

* Minimale Speicherallokationen während der Erzeugung. Die Factory erzeugt Sammlungen nur bei der Device-Initialisierung.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Instanziierte Objekte benötigen stets einen gültigen `ILogger`.
    
* `CreateDevices` erfordert einen gültigen, instanziierten `SilkNetInputContext`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**:
    
    * `CreateDevices` gibt niemals `null` zurück.
        
    * Ein Gerät kann niemals gleichzeitig an mehrere `IInputSink`-Instanzen gebunden werden (`TryRegister`-Guard).
        
* **Invarianten**:
    
    * Nach `Dispose()` sind alle gerätespezifischen Event-Registrierungen aufgehoben.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* `SilkNetInputDeviceFactory` besitzt keinen Cycle.
    
* `SilkNetInputDevice` definiert über `IInputDeviceCycle` folgenden Geräte-Lifecycle für abgeleitete Klassen:
    
    1. `Initialize()` (Geräte-Setup)
        
    2. `RegisterEvents(sink)` (Event-Abonnement)
        
    3. `Poll()` (Regelmäßiges Abfragen pro Frame, falls erforderlich)
        
    4. `UnregisterEvents()` / `Dispose()` (Teardown)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt die abzuarbeitenden abstrakten Methoden und die Basisschutz-Logik für Sink-Registrierungen während dieses Lifecycle bereit.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `RegisterEvents` oder `Poll` nicht ausgeführt werden, empfängt das Engine-Input-System keine hardwareseitigen Eingabesignale von den jeweiligen Geräten.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt die Geräte-Erzeugung und die Einbindung der Basisklasse in die Sink-Pipeline:

```mermaid
graph TD
    Ctx[SilkNetInputContext] -->|Config & Native Context| Factory[SilkNetInputDeviceFactory]

    Factory -->|Erzeugt basierend auf Config| KB[SilkNetKeyboardDevice]
    Factory -->|Erzeugt basierend auf Config| MS[SilkNetMouseDevice]
    Factory -->|Erzeugt basierend auf Config| GP[SilkNetGamepadDevice]

    subgraph Hierarchy["SilkNetInputDevice Hierarchy"]
        Base[SilkNetInputDevice]
        KB
        MS
        GP
    end

    Base -->|Base Type| KB
    Base -->|Base Type| MS
    Base -->|Base Type| GP

    Sink[IInputSink] -->|RegisterEvents| Base
    Base -->|Guard: TryRegister| AttachedSink[Attached Sink]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    class IInputDeviceCycle {
        <<interface>>
        +Initialize()
        +RegisterEvents(sink)
        +UnregisterEvents()
        +Poll()
    }
    
    class IDisposable {
        <<interface>>
        +Dispose()
    }
    
    class SilkNetInputDevice {
        <<abstract>>
        #ILogger logger
        #IInputSink sink
        -bool isRegistered
        +Name* string
        +IsConnected* bool
        #TryRegister(sink) bool
        #TryUnregister() bool
        +Initialize()*
        +RegisterEvents(sink)*
        +UnregisterEvents()*
        +Poll()*
        +Dispose()
    }
    
    class SilkNetInputDeviceFactory {
        <<sealed>>
        -ILogger logger
        +CreateDevices(context) IReadOnlyList~IInputDeviceCycle~
    }
    
    class SilkNetKeyboardDevice
    class SilkNetMouseDevice
    class SilkNetGamepadDevice
    
    IInputDeviceCycle <|.. SilkNetInputDevice
    IDisposable <|.. SilkNetInputDevice
    
    SilkNetInputDevice <|-- SilkNetKeyboardDevice
    SilkNetInputDevice <|-- SilkNetMouseDevice
    SilkNetInputDevice <|-- SilkNetGamepadDevice
    
    SilkNetInputDeviceFactory ..> SilkNetKeyboardDevice : erzeugt
    SilkNetInputDeviceFactory ..> SilkNetMouseDevice : erzeugt
    SilkNetInputDeviceFactory ..> SilkNetGamepadDevice : erzeugt
```

* **Interfaces**:
    
    * `IInputDeviceCycle`
        
    * `IInputSink`
        
    * `ILogger`
        
    * `IDisposable`
        
* **Enums**:
    
    * `LogCategory`
        
* **Klassen**:
    
    * `SilkNetInputDeviceFactory`
        
    * `SilkNetInputDevice`
        
    * `SilkNetInputContext`
        
    * `SilkNetKeyboardDevice`
        
    * `SilkNetMouseDevice`
        
    * `SilkNetGamepadDevice`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger`
        

## 📄 Weitere relevante Dokumentation

* `IInputDeviceCycle` API-Spezifikation
    
* `IInputSink` Event-Verarbeitungs-Dokumentation
    
* SilkNet Input Context & Configuration Guide
    

---
