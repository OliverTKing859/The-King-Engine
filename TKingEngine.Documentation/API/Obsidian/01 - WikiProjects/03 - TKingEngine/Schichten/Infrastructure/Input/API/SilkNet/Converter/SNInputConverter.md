---
Datum: 30.07.2026
Aktualisiert: 28.08.2026
Siehe auch:
  - "[[InputBackendSubsystem]]"
  - "[[SNInputBackend]]"
  - "[[SNInputDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Input
  - SilkNet
  - Converter
---

# 🛠️ Input Converter Infrastruktur & Silk.NET Anbindungen

Die Klassen `ConverterBuilder`, `SilkNetGamepadConverter`, `SilkNetKeyConverter` und `SilkNetMouseConverter` bilden die Konvertierungsschicht für Eingabedaten innerhalb des Input-Subsystems. Sie übersetzen externe Backend-Eingabetypen (Silk.NET) in deterministische, engine-interne Repräsentationen (`GamepadButton`, `KeyCode`, `MouseButton`) und nutzen dafür unveränderliche, vorgefrostete Lookup-Tabellen.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure.Input`
    
* **Namespace**:
    
    * `TKingEngine.Infrastructure.Input.Backend.Converter.Helper` (`ConverterBuilder`)
        
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Gamepad` (`SilkNetGamepadConverter`)
        
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Keyboard` (`SilkNetKeyConverter`)
        
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Mouse` (`SilkNetMouseConverter`)
        
* **Klasse**:
    
    * `TKingEngine.Infrastructure.Input.Backend.Converter.Helper.ConverterBuilder`
        
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Gamepad.SilkNetGamepadConverter`
        
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Keyboard.SilkNetKeyConverter`
        
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Mouse.SilkNetMouseConverter`
        
* **Verwendete Abstraktionen**:
    
    * `System.Collections.Frozen.FrozenDictionary<TSource, TTarget>`
        

### ❓ Warum existiert diese Klasse?

* **`ConverterBuilder`**: Bietet eine wiederverwendbare, zentrale Hilfslogik zum Erstellen unlösbarer, immutabler Lookup-Tabellen (`FrozenDictionary`), um Duplikation bei der Initialisierung von Konvertierungs-Dictionaries zu vermeiden.
    
* **`SilkNetGamepadConverter`**: Stellt die Konvertierungsgrenze zwischen Silk.NET Gamepad-Tasten (`Silk.NET.Input.ButtonName`) und den Engine-Gamepad-Tasten (`GamepadButton`) bereit.
    
* **`SilkNetKeyConverter`**: Stellt die Konvertierungsgrenze zwischen Silk.NET Tastatur-Tasten (`Silk.NET.Input.Key`) und den Engine-Tastaturcodes (`KeyCode`) bereit.
    
* **`SilkNetMouseConverter`**: Stellt die Konvertierungsgrenze zwischen Silk.NET Maustasten (`Silk.NET.Input.MouseButton`) und den Engine-Maustasten (`EngineMouseButton`) bereit.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `SilkNetGamepadConverter` $\rightarrow$ `ConverterBuilder`
        
    * `SilkNetKeyConverter` $\rightarrow$ `ConverterBuilder`
        
    * `SilkNetMouseConverter` $\rightarrow$ `ConverterBuilder`
        
* **Verträge / Schnittstellen**:
    
    * Keine expliziten Interfaces implementiert.
        
* **Klasseneigenschaften**:
    
    * `ConverterBuilder`: `internal class` (Instanziierbar, interne Hilfsklasse).
        
    * `SilkNetGamepadConverter`: `internal static class` (Statische Nutzenklasse).
        
    * `SilkNetKeyConverter`: `internal static class` (Statische Nutzenklasse).
        
    * `SilkNetMouseConverter`: `internal static class` (Statische Nutzenklasse).
        

### ❓ Warum wurde diese Architektur entschieden?

* **Warum wurde diese Umgesetzt?**:
    
    * **Zero-Allocation & Performance**: Die Verwendung von `FrozenDictionary` garantiert extrem schnelle $O(1)$-Lookups während der Input-Verarbeitung im Runtime-Loop ohne Laufzeit-Allokationen.
        
    * **Entkopplung**: Die Engine-Architektur wird von externen Drittanbieter-Bibliotheken (`Silk.NET`) isoliert. Subsysteme der Engine arbeiten ausschließlich mit engine-eigenen Enums.
        
* **Hätte es Alternativen gegeben?**:
    
    * `Switch`-Statements oder Standard-`Dictionary`: Hätten höhere Lookup-Overheads oder fehlende Immutabilität bedeutet.
        

### ❓ Fehlerverhalten?

* **Was passiert genau bei Exception Fehlern?**:
    
    * Wenn ein nicht gemappter Key/Button über die `TryConvert`-Methoden angefragt wird, wird **keine Exception** geworfen.
        
* **Werden Fehler behandelt oder weitergegeben?**:
    
    * `TryConvert` gibt stattdessen `false` zurück und gibt über den `out`-Parameter den Standardwert (`default`) des Ziel-Enums zurück.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Beim ersten Aufruf der statischen Konverter-Klassen wird über ein privates `IEnumerable` ein Mapping von Quell- auf Ziel-Enums definiert. Der `ConverterBuilder.Build` nimmt dieses Sequence-Mapping entgegen, baut temporär ein `Dictionary` auf und friert dieses über `.ToFrozenDictionary()` schreibgeschützt ein. Bei eingehenden Eingabe-Events greift die `TryConvert`-Methode direkt auf dieses `FrozenDictionary` zu.

### ❓ Welche Prozesse führt sie aus?

1. **Einfrieren der Mappings (Statische Initialisierung)**: Erzeugt das `FrozenDictionary` für Gamepad-, Key- oder Mouse-Mappings einmalig beim Laden der jeweiligen statischen Klasse.
    
2. **Lookup / Konvertierung**:
    
    * `SilkNetGamepadConverter.TryConvert(ButtonName button, out GamepadButton value)`
        
    * `SilkNetKeyConverter.TryConvert(Key key, out KeyCode value)`
        
    * `SilkNetMouseConverter.TryConvert(SilkMouseButton button, out EngineMouseButton value)`
        
* **Was darf sie nicht tätigen?**: Sie darf Mappings zur Laufzeit weder verändern noch operative Input-Events verarbeiten oder speichern.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt reine Übersetzungsausführungen für Backend-Input-Handler durch.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Vorhalten unveränderlicher Konvertierungstabellen zwischen Silk.NET und Engine-Typen.
        
    * Bereitstellung einer sicheren Lookup-Schnittstelle (`TryConvert`).
        
    * Sicheres Erzeugen von `FrozenDictionary`-Instanzen (`ConverterBuilder`).
        
* **Nicht Verantwortlich für**:
    
    * Das Abfangen von Hardware-Events.
        
    * Das Verwalten von Tasten-Zuständen (Pressed/Released).
        
    * Event-Polling oder Dispatching.
        
* **Andere Klassen sind verantwortlich für**:
    
    * `InputState` / Input-Backend-Handler: Erfassen der Backend-Events und Weiterleitung unter Nutzung dieser Konverter.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IEnumerable<(TSource Key, TTarget Value)>` an `ConverterBuilder.Build`.
        
    * External Silk.NET Key/Button Enums (`ButtonName`, `Key`, `SilkMouseButton`) an `TryConvert`.
        
* **Output**:
    
    * `FrozenDictionary<TSource, TTarget>` von `ConverterBuilder.Build`.
        
    * `bool` (Erfolg des Lookups) und `out` Engine Enums (`GamepadButton`, `KeyCode`, `EngineMouseButton`).
        
* **Datenfluss**: Eingehender Silk.NET Input-Enum $\rightarrow$ `TryConvert()` Lookup im `FrozenDictionary` $\rightarrow$ Mapped Engine Input-Enum + `bool`.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **♻️ Thread-Sicher (Thread-Safe)**
    
* **Warum ist dieses Verhalten so?**: Nach der statischen Initialisierung greifen die Konverter ausschließlich lesend auf ein schreibgeschütztes `FrozenDictionary` zu. Concurrent-Lesezugriffe über mehrere Threads sind vollkommen gefahrlos.
    

### ❓ Hat es besondere Performance Regeln?

* Baut auf `FrozenDictionary` auf, was speziell für Lookups auf unveränderlichen Datenmengen optimiert ist.
    
* Keine Garbage-Collection-Allokationen während der `TryConvert`-Aufrufe zur Laufzeit.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Die Schlüssel-Typen `TSource` müssen `notnull` sein.
    

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**: `Map` ist nach der Initialisierung niemals `null` und garantiert Immutabilität.
    
* **Invarianten**: Mappings verändern sich zur Laufzeit unter keinen Umständen.
    
* **Welche Regeln**:
    
    * Nicht unterstützte Tasten/Buttons liefern bei `TryConvert` immer `false` und den Standardwert des Ziel-Enums.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Diese Klassen besitzen **keinen Frame-Cycle**.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

* Nicht relevant (Statische Konvertierungswerkzeuge ohne Lifecycle).
    

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

* Nicht relevant.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm beschreibt den Datenfluss bei der Umwandlung von Silk.NET Input-Events in Engine-Eingaben:

```mermaid
graph LR
    SilkInput[Silk.NET Input Event] -->|Raw Key/Button Enum| Converter[SilkNet*Converter]
    Converter -->|Delegiert Erstellung| Builder[ConverterBuilder]
    Builder -->|Erzeugt| FrozenMap[(FrozenDictionary)]
    Converter -->|TryConvert Lookup| FrozenMap
    FrozenMap -->|Mapped Engine Enum| EngineInput[Engine Input System]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    class ConverterBuilder {
        <<internal>>
        +Build~TSource, TTarget~(mappings) FrozenDictionary
    }
    
    class SilkNetGamepadConverter {
        <<internal static>>
        -FrozenDictionary Map
        +TryConvert(ButtonName, out GamepadButton) bool
        -GetMappings() IEnumerable
    }
    
    class SilkNetKeyConverter {
        <<internal static>>
        -FrozenDictionary Map
        +TryConvert(Key, out KeyCode) bool
        -GetMappings() IEnumerable
    }
    
    class SilkNetMouseConverter {
        <<internal static>>
        -FrozenDictionary Map
        +TryConvert(SilkMouseButton, out EngineMouseButton) bool
        -GetMappings() IEnumerable
    }
    
    SilkNetGamepadConverter ..> ConverterBuilder : nutzt
    SilkNetKeyConverter ..> ConverterBuilder : nutzt
    SilkNetMouseConverter ..> ConverterBuilder : nutzt
```

* **Interfaces**:
    
    * Keine
        
* **Enums**:
    
    * `Silk.NET.Input.ButtonName`
        
    * `Silk.NET.Input.Key`
        
    * `Silk.NET.Input.MouseButton` (Silk)
        
    * `TKingEngine.API.Module.Input.Mapping.Gamepad.GamepadButton`
        
    * `TKingEngine.API.Module.Input.Mapping.Keyboard.KeyCode`
        
    * `TKingEngine.API.Module.Input.Mapping.Mouse.MouseButton` (Engine)
        
* **Klassen**:
    
    * `ConverterBuilder`
        
    * `SilkNetGamepadConverter`
        
    * `SilkNetKeyConverter`
        
    * `SilkNetMouseConverter`
        
* **Systeme**:
    
    * `System.Collections.Frozen`
        

## 📄 Weitere relevante Dokumentation

* Silk.NET Input Documentation
    
* TKingEngine Input System Pipeline Specification
    

---
