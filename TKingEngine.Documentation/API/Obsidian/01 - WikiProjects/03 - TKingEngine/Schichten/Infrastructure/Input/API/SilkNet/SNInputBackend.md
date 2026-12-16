---
Datum: 30.07.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[InputBackendSubsystem]]"
  - "[[SNInputConverter]]"
  - "[[SNInputDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Input
  - SilkNet
  - Backend
---

# 🧠 SilkNetInputBackend & SilkNetInputContext

Die Klassen `SilkNetInputBackend` (welche das Interface `IInputBackend` implementiert) und `SilkNetInputContext` bilden die Infrastruktur-Schnittstelle der Engine zu den nativen Eingabesystemen von `Silk.NET`. Sie sind verantwortlich für die verzögerte (deferred) Initialisierung des nativen Input-Kontexts sowie die anschließende Erzeugung und Bereitstellung der konfigurierten Eingabegeräte.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure.Input.API.SilkNet`
    
* **Namespace**: 
    
    * `TKingEngine.Infrastructure.Input.API.SilkNet`
        
* **Klasse**:
    
    * `SilkNetInputBackend`
        
    * `SilkNetInputContext`
        
* **Verwendete Abstraktionen**:
    
    * `IInputBackend`
        
    * `IWindowInputContext`
        
    * `IInputDeviceCycle`
        
    * `IMouseDeltaReset`
        

### ❓ Warum existiert diese Klasse?

* **`SilkNetInputBackend`**: Dient als konkrete Backend-Implementierung für Silk.NET im Input-System der Engine. Sie kapselt die verzögerte Bereitstellung des nativen Input-Kontexts und orchestriert das Erzeugen der Eingabegeräte.
    
* **`SilkNetInputContext`**: Bildet die explizite Infrastruktur-Grenze zwischen dem abstrakten `IWindowInputContext` der Engine und dem nativen `Silk.NET.Input.IInputContext`. Sie speichert den nativen Konfigurationsobjekt-Bezug für die spätere Geräteerzeugung.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `SilkNetInputBackend` besitzt ein `InputBackendContext`-Feld sowie eine Instanz der `SilkNetInputDeviceFactory`.
        
    * `SilkNetInputBackend` hält eine optionale/verzögerte Referenz auf `SilkNetInputContext`.
        
    * `SilkNetInputContext` verweist auf den nativen `Silk.NET.Input.IInputContext` (`Native`) und die `InputConfig` (`Config`).
        
* **Verträge / Schnittstellen**:
    
    * `SilkNetInputBackend` implementiert `IInputBackend`.
        
    * `SilkNetInputContext` führt einen expliziten Cast von `IWindowInputContext` auf `SilkNetWindowInputContext` durch.
        
* **Klasseneigenschaften**:
    
    * `SilkNetInputBackend`: `internal sealed`
        
    * `SilkNetInputContext`: `internal sealed`
        

#### **Schnittstellen-Dokumentationen**

##### `IInputBackend`
Definiert den Vertrag für Eingabe-Backends inklusive der Methoden `Initialize()`, `GetDevices()` und `GetMouseResetDelta()`.

### ❓ Warum wurde diese Architektur entschieden?

* **Verzögerte Ressourcenallokation (Deferred Initialization)**: Durch die Trennung von Konstruktor und `Initialize()` werden native Silk.NET-Ressourcen erst dann erzeugt, wenn das Fenstersystem und der Input-Kontext vollständig einsatzbereit sind.
    
* **Infrastruktur-Seam**: `SilkNetInputContext` isoliert native Silk.NET-Typen von der restlichen Engine-Logik.
    

### ❓ Fehlerverhalten?

* **Null-Prüfungen**:
    
    * `SilkNetInputBackend` Konstruktor wirft eine `ArgumentNullException`, wenn `context` `null` ist (`ArgumentNullException.ThrowIfNull(context)`).
        
    * `SilkNetInputContext` Konstruktor wirft eine `ArgumentNullException`, wenn `windowInputContext` oder `deviceConfig` `null` sind (`ArgumentNullException.ThrowIfNull(...)`).
        
* **Status-Prüfung / Lifecycle-Fehler**:
    
    * Wird `GetDevices()` aufgerufen, bevor `Initialize()` ausgeführt wurde (oder falls `silkNetInputdeviceFactory` `null` ist), wirft `SilkNetInputBackend` eine `InvalidOperationException`.
        
* **Typ-Casting**:
    
    * `SilkNetInputContext` castet `windowInputContext` direkt zu `SilkNetWindowInputContext`. Passt der übergebene Typ nicht, tritt eine `InvalidCastException` auf.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`SilkNetInputBackend` nimmt bei der Konstruktion den `InputBackendContext` und einen `ILogger` entgegen und erzeugt intern eine `SilkNetInputDeviceFactory`. Erst beim Aufruf von `Initialize()` wird ein `SilkNetInputContext` erzeugt, welcher aus dem `IWindowInputContext` den nativen `Silk.NET.Input.IInputContext` extrahiert. Anschließend erzeugt `GetDevices()` über die Factory die entsprechenden Eingabegeräte.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion (`SilkNetInputBackend`)**: Speichert den `InputBackendContext` und instanziiert die `SilkNetInputDeviceFactory` mit dem übergebenen Logger.
    
2. **Initialisierung (`Initialize`)**: Erzeugt `SilkNetInputContext`, welcher den abstrakten Fenster-Kontext zu `SilkNetWindowInputContext` castet und dessen `Native`-Objekt sowie die `InputConfig` liest.
    
3. **Geräte-Abruf (`GetDevices`)**: Validiert, dass `Initialize()` aufgerufen wurde, und delegiert die Erzeugung der `IReadOnlyList<IInputDeviceCycle>` an `silkNetInputdeviceFactory.CreateDevices(silkNetInputContext)`.
    
4. **Maus-Delta-Reset (`GetMouseResetDelta`)**: Gibt explizit `null` zurück.
    
* **Was darf sie nicht tätigen?**: Sie erzeugt native Ressourcen nicht direkt im Konstruktor und liest selbst keine Hardware-Eingaben aus.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie erfüllt die Infrastruktur-Aufgabe des Input-Backends für das übergeordnete Input-System.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Kapselung der Erzeugung des nativen Silk.NET Input-Kontexts.
        
    * Bereitstellung der konfigurierten Eingabegeräte über die `SilkNetInputDeviceFactory`.
        
    * Einhaltung der Initialisierungsreihenfolge (`Initialize()` vor `GetDevices()`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte Verarbeitung der Input-Events der einzelnen Geräte.
        
    * Die Verwaltung der Fenster-Lifecycle-Zustände.
        
* **Andere Klassen sind verantwortlich für**:
    
    * `SilkNetInputDeviceFactory`: Die konkrete Erzeugung der einzelnen Geräte-Instanzen.
        
    * `SilkNetWindowInputContext`: Bereitstellung des nativen Silk.NET `IInputContext`.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` und `InputBackendContext context` via Konstruktor.
        
    * `IWindowInputContext` und `InputConfig` (enthalten in `InputBackendContext`).
        
* **Output**:
    
    * `IReadOnlyList<IInputDeviceCycle>` via `GetDevices()`.
        
    * `IMouseDeltaReset?` (liefert stets `null`) via `GetMouseResetDelta()`.
        
    * `SilkInputContext Native` und `InputConfig Config` über Properties von `SilkNetInputContext`.
        
* **Datenfluss**: Der Fenster-Kontext wird über `InputBackendContext` hineingereicht, in `SilkNetInputContext` entpackt, von der `SilkNetInputDeviceFactory` verarbeitet und als Liste von `IInputDeviceCycle`-Geräten ausgegeben.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Die Initialisierung und Bereitstellung von Input-Backends und nativen Fenster-Kontexten findet deterministisch im Haupt-/Render-Thread während der Startphase der Engine statt. Synchronisationsmechanismen sind nicht vorhanden.
    

### ❓ Hat es besondere Performance Regeln?

* Keine Allokationen im laufenden Betrieb. Allokationen von Kontext und Geräten finden ausschließlich einmalig während der Initialisierungsphase (`Initialize` / `GetDevices`) statt.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* `Initialize()` **muss** vor `GetDevices()` aufgerufen werden.
    
* Der in `InputBackendContext` enthaltene `IWindowInputContext` muss zwingend eine Instanz von `SilkNetWindowInputContext` sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Nach erfolgreichem `Initialize()` ist `silkNetInputContext` nicht mehr `null`.
    
* **Invarianten**: `GetMouseResetDelta()` gibt stets `null` zurück.
    
* **Regeln**: Es darf nicht `GetDevices()` aufgerufen werden, ohne zuvor `Initialize()` ausgeführt zu haben.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Lifecycle ist ein einmaliger Initialisierungs-Cycle während des Engine-Starts:
    
    1. Instanziierung (`SilkNetInputBackend`)
        
    2. `Initialize()`
        
    3. `GetDevices()`
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt sicher, dass der native Input-Kontext erst erzeugt wird, wenn das Fenstersystem bereit ist, und liefert die initialisierten Geräte an das übergeordnete System.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `Initialize()` nicht aufgerufen, schlägt der Aufruf von `GetDevices()` mit einer `InvalidOperationException` fehl, wodurch keine Eingabegeräte geladen werden können.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm beschreibt den Daten- und Aufruffluss während der Initialisierung:

```mermaid
graph LR
    IBC[InputBackendContext] -->|WindowInputContext & DeviceConfig| Backend[SilkNetInputBackend]
    Backend -->|Initialize| Context[SilkNetInputContext]
    Context -->|Extract Native Context| Native[Silk.NET IInputContext]
    Backend -->|GetDevices| Factory[SilkNetInputDeviceFactory]
    Context -->|Passed to| Factory
    Factory -->|Creates| Devices[IReadOnlyList IInputDeviceCycle]
```

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    class IInputBackend {
        <<interface>>
        +Initialize()
        +GetDevices() IReadOnlyList~IInputDeviceCycle~
        +GetMouseResetDelta() IMouseDeltaReset
    }

    class SilkNetInputBackend {
        -InputBackendContext context
        -SilkNetInputContext silkNetInputContext
        -SilkNetInputDeviceFactory silkNetInputdeviceFactory
        +Initialize()
        +GetDevices() IReadOnlyList~IInputDeviceCycle~
        +GetMouseResetDelta() IMouseDeltaReset
    }

    class SilkNetInputContext {
        +SilkInputContext Native
        +InputConfig Config
    }

    class SilkNetWindowInputContext {
        +SilkInputContext Native
    }

    class IWindowInputContext {
        <<interface>>
    }

    IInputBackend <|.. SilkNetInputBackend
    SilkNetInputBackend --> SilkNetInputContext : erzeugt & nutzt
    SilkNetInputBackend --> InputBackendContext : liest
    SilkNetInputContext ..> SilkNetWindowInputContext : castet von IWindowInputContext
    SilkNetWindowInputContext --|> IWindowInputContext
```

* **Interfaces**:
     
    * `IInputBackend`
        
    * `IWindowInputContext`
        
    * `IInputDeviceCycle`
        
    * `IMouseDeltaReset`
        
* **Klassen**:
    
    * `SilkNetInputBackend`
        
    * `SilkNetInputContext`
        
    * `SilkNetWindowInputContext`
        
    * `InputBackendContext`
        
    * `SilkNetInputDeviceFactory`
        
    * `InputConfig`
        
* **Systeme**:
    
    * `Silk.NET.Input` (`IInputContext`)
        
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        

## 📄 Weitere relevante Dokumentation

* `IInputBackend` API-Dokumentation
    
* Engine Input Lifecycle Specification
    
* Silk.NET Integration Guide
    

---
