---
Datum: 29.08.2026
Siehe auch:
  - "[[SNInputDevice]]"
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
  - Keyboard
---

# ⌨️ SilkNetKeyboardDevice

Die Klasse `SilkNetKeyboardDevice` ist eine gerätespezifische Eingabekomponente der Engine-Infrastruktur. Sie übersetzt native Tastatur-Events der Silk.NET-Bibliothek in einheitliche Engine-Eingabesignale und leitet diese ereignisbasiert an ein registriertes `IInputSink` weiter.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure.Input.API.SilkNet`
    
* **Namespace**: 
    
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Keyboard`
        
* **Verwendete Abstraktionen**:
    
    * `SilkNetInputDevice` (Basisklasse)
        
    * `IInputSink` (Ziel-Schnittstelle für Events)
        
    * `IInputContext` & `IKeyboard` (Silk.NET Abstraktionen)
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als Brücke zwischen der nativen Tastatureingabe der Plattform/Silk.NET und dem internen Eingabesystem der Engine. Sie kapselt den Zugriff auf das Silk.NET `IKeyboard`-Handle, konvertiert native Silk.NET-Tastencodes in Engine-Tastencodes und abstrahiert das ereignisbasierte Framework-Verhalten nach außen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `SilkNetInputDevice` – *Abstrakte Basisklasse, von der `SilkNetKeyboardDevice` erbt.*
        
    * `SilkNetKeyConverter` – *Statische Hilfsklasse zur Konvertierung von Silk.NET-Keys in Engine-KeyCodes.*
        
    * `IInputContext` – *Silk.NET-Eingabekontext zum Abrufen der Tastaturinstanz.*
        
    * `IKeyboard` – *Silk.NET-Schnittstelle der physischen/virtuellen Tastatur.*
        
* **Verträge / Schnittstellen**:
    
    * `IInputSink` – *Schnittstelle zur Weitergabe der konvertierten Eingabe-Events (`OnKeyDown`, `OnKeyUp`).*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht weitervererbt werden).
        
    * `internal` (Nur innerhalb des Assemblies/Infrastrukturmoduls sichtbar).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt Vererbung (`SilkNetInputDevice`) und das Adapter-Muster, um plattformspezifische Eingabelogik vollständig von der Engine-Kernlogik zu trennen.

* **Gründe für das Design:**
    
    * **Ereignisbasierte Verarbeitung:** Tastatureingaben werden über native Events (`KeyDown`, `KeyUp`) verarbeitet, anstatt den Zustand kontinuierlich abzufragen (Polling).
        
    * **Entkopplung durch Converter:** Die Zuordnung nativer Tasten erfolgt in einer dedizierten Übersetzungsschicht (`SilkNetKeyConverter`), was die Wartbarkeit erhöht.
        
    * **Sicheres Lifecycle-Handling:** Das Binden und Entbinden der nativen Events wird zentral über die geerbte `TryRegister`/`TryUnregister`-Logik der Basisklasse geschützt.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn `context` `null` ist, wird eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(context)`).
    
* **Fehlende Tastatur:** Wenn kein Tastaturgerät verfügbar ist (`context.Keyboards.Count == 0`), bleibt `keyboard` auf `null`. Operationen wie `Initialize()` oder `RegisterEvents()` brechen mit einer Log-Warnung ab, ohne Ausnahmen zu werfen.
    
* **Konvertierungsfehler:** Wenn `SilkNetKeyConverter.TryConvert` für eine Taste fehlschlägt, wird das Event ignoriert und nicht an den Sink weitergeleitet.
    
* **Fehlender Sink:** Ist `sink` nicht gesetzt (`null`), bricht die Event-Weiterleitung lautstarkslos ab.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Beim Erzeugen greift die Klasse auf das erste verfügbare `IKeyboard` des übergebenen `IInputContext` zu. Bei `RegisterEvents()` verbindet sie ihre internen Handler (`OnKeyDown`, `OnKeyUp`) mit den Events des Silk.NET `IKeyboard`. Tritt ein Eingabe-Event ein, konvertiert der `SilkNetKeyConverter` den nativen Code und leitet das Signal an das `IInputSink` weiter.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Entnimmt die erste Tastatur aus `context.Keyboards` (falls vorhanden) und reicht den `logger` an die Basisklasse weiter.
    
2. **Initialisierung (`Initialize`):** Prüft den Verbindungsstatus und protokolliert den Zustand (Warnung bei fehlender Tastatur, Debug bei Erfolg).
    
3. **Event-Registrierung (`RegisterEvents`):** Registriert `OnKeyDown` und `OnKeyUp` am nativen `IKeyboard`-Objekt, sofern ein Sink erfolgreich gebunden werden kann.
    
4. **Event-Derogation (`UnregisterEvents`):** Meldet die Event-Handler vom nativen `IKeyboard` ab.
    
5. **Event-Verarbeitung (`OnKeyDown` / `OnKeyUp`):** Übersetzung des Tasten-Enums via `SilkNetKeyConverter` und Weitergabe an `sink.OnKeyDown` bzw. `sink.OnKeyUp`.
    
* **Was darf sie nicht tätigen?**: Sie darf keine Abfrage-Operationen (`Poll()`) ausführen, Tasten-Zustände manuell speichern oder Logik für Tastenkombinationen/Aktionen ausführen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie fungiert als Übersetzer und Zulieferer für das geräteunabhängige `IInputSink`.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung des Zugriffs und Verbindungsstatus der Silk.NET-Tastatur (`Name`, `IsConnected`).
        
    * Anbinden und Abmelden nativer Silk.NET-Tastaturevents.
        
    * Konvertierung nativer Silk.NET-Tastenwerte in Engine-KeyCodes.
        
    * Weiterleitung von Tastendruck- und -freigabe-Events an ein `IInputSink`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte Verwaltung von Frame-Zuständen (z. B. "JustPressed").
        
    * Das kontinuierliche Abfragen von Tastaturzuständen (`Poll()` ist leer).
        
    * Die Verwaltung mehrerer Tastaturen gleichzeitig (nutzt nur die erste gefundene).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IInputContext` und `ILogger` über den Konstruktor.
        
    * Native Silk.NET-Events (`keyboard.KeyDown`, `keyboard.KeyUp`) mit den Parametern `IKeyboard`, `Key` und `scancode`.
        
    * Registrierungsobjekt `IInputSink` über `RegisterEvents`.
        
* **Output**:
    
    * Engine-Eingabesignale über `sink.OnKeyDown(keyCode)` und `sink.OnKeyUp(keyCode)`.
        
    * Log-Ausgaben über die geerbte `logger`-Instanz.
        
* **Datenfluss**: Native Silk.NET Key-Events $\rightarrow$ `SilkNetKeyboardDevice` $\rightarrow$ `SilkNetKeyConverter` $\rightarrow$ Engine `KeyCode` $\rightarrow$ `IInputSink`.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Das Binden von Events sowie der Empfang nativer Eingaben erfolgt deterministisch im Kontext des Engine- bzw. Windowing-Threads.
    

### ❓ Hat es besondere Performance Regeln?

* Minimale Allokation und direkter Durchfluss: Die Konvertierung erfolgt über eine statische Konverter-Methode (`TryConvert`), und Events werden ohne Zwischenspeicherung direkt an das `IInputSink` weitergereicht. `Poll()` ist als leere Methode frei von Verarbeitungs-Overhead.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Es muss ein gültiger `IInputContext` übergeben werden.
    
* Damit Events weitergeleitet werden, muss zuvor `RegisterEvents(sink)` mit einem gültigen `IInputSink` aufgerufen worden sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Wenn `IsConnected` `true` zurückgibt, ist die interne `keyboard`-Referenz garantiert nicht `null`.
    
* **Invarianten**: Der Methodenaufruf `Poll()` hat zu keinem Zeitpunkt Auswirkungen auf den Zustand.
    
* **Regeln**: Es werden nur Tasten-Events weitergeleitet, deren nativer `Key`-Wert erfolgreich durch den `SilkNetKeyConverter` übersetzt werden kann.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Lifecycle der Klasse orientiert sich am Event-System des Window-Backends:
    
    1. Instanziierung (`Constructor`)
        
    2. Initialisierung (`Initialize()`)
        
    3. Event-Registrierung (`RegisterEvents(sink)`)
        
    4. Ereignisgesteuerte Signalverarbeitung (bei Tastenkombinationen / Tastendrücken)
        
    5. Event-Abmeldung (`UnregisterEvents()`)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt die Übersetzungsschicht während der aktiven Event-Phase dar und sorgt für ein sauberes An- und Abmelden am nativen Framework.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Werden die Events nicht registriert (`RegisterEvents`), werden keine Tastatureingaben von Silk.NET an die Engine weitergeleitet. Wird `UnregisterEvents` beim Beenden/Wechsel nicht aufgerufen, kann es zu Speicherlecks oder verwaisten Event-Referenzen kommen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm beschreibt den Daten- und Eventfluss der Tastatureingabe:

```mermaid
graph LR
    Native[Silk.NET IKeyboard Event] -->|KeyDown / KeyUp| Device[SilkNetKeyboardDevice]
    Device -->|Key| Converter[SilkNetKeyConverter]
    Converter -->|KeyCode| Device
    Device -->|OnKeyDown / OnKeyUp| Sink[IInputSink]
````

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    class SilkNetInputDevice {
        <<abstract>>
        #ILogger logger
        #IInputSink sink
        +TryRegister(sink) bool
        +TryUnregister() bool
    }

    class SilkNetKeyboardDevice {
        -IKeyboard keyboard
        +Name string
        +IsConnected bool
        +Initialize()
        +RegisterEvents(sink)
        +UnregisterEvents()
        +Poll()
        -OnKeyDown(keyboard, key, scancode)
        -OnKeyUp(keyboard, key, scancode)
    }

    class SilkNetKeyConverter {
        <<static>>
        +TryConvert(key, out keyCode) bool
    }

    class IInputSink {
        <<interface>>
        +OnKeyDown(keyCode)
        +OnKeyUp(keyCode)
    }

    class IInputContext {
        <<interface>>
        +Keyboards IReadOnlyList~IKeyboard~
    }

    SilkNetInputDevice <|-- SilkNetKeyboardDevice
    SilkNetKeyboardDevice ..> SilkNetKeyConverter : nutzt
    SilkNetKeyboardDevice ..> IInputSink : leitet Events an
    SilkNetKeyboardDevice ..> IInputContext : bezieht Tastatur von
```

* **Interfaces**:
    
    * `IInputSink`
        
    * `IInputContext`
        
    * `IKeyboard`
        
* **Enums**:
    
    * `Silk.NET.Input.Key`
        
    * `KeyCode` (Engine Internal / API)
        
* **Klassen**:
    
    * `SilkNetKeyboardDevice`
        
    * `SilkNetInputDevice`
        
    * `SilkNetKeyConverter`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        
    * `Silk.NET.Input`
        

## 📄 Weitere relevante Dokumentation

* Silk.NET Input Documentation
    
* Engine Input Subsystem Specification
    

---
