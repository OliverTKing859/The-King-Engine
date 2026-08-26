---
Datum: 30.07.2026
Siehe auch:
  - "[[InputBackendSubsystem]]"
  - "[[SNInputBackend]]"
  - "[[SNInputDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Input
  - SilkNet
---

# ⚙️ Silk-Net Input-Konverter (`SilkNetKeyConverter`, `SilkNetMouseConverter`, `SilkNetGamepadConverter`)

Die statischen Konverterklassen bilden die zentrale Übersetzungsschicht zwischen dem externen Silk.NET-Input-Backend und den internen Eingabe-Enums der TKingEngine.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespaces**:
    
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Keyboard` (`SilkNetKeyConverter`)
        
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Mouse` (`SilkNetMouseConverter`)
        
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Gamepad` (`SilkNetGamepadConverter`)
        
* **Implementierungen**:
    
    * `internal static class SilkNetKeyConverter`
        
    * `internal static class SilkNetMouseConverter`
        
    * `internal static class SilkNetGamepadConverter`
        

### ❓ Warum existiert diese Klasse?

Die Konverter-Klassen existieren als Isolationsgrenze (Isolation Boundary) zwischen dem externen Silk.NET Input-Backend und der internen Eingabe-Repräsentationsschicht der Engine. Sie transformieren hardware- und backend-spezifische Tasten-, Maus- und Gamepad-Aufzählungen in engine-eigene Enums (`KeyCode`, `EngineMouseButton`, `GamepadButton`), um eine backendunabhängige Eingabeverarbeitung innerhalb der Engine zu ermöglichen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klasseneigenschaften**:
    
    * `internal static` (Statische Hilfsklassen, nicht instanziierbar und nicht vererbbar).
        

* **Verträge / Typbeziehungen**:
    
    * `Silk.NET.Input.Key` .-> `TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard.KeyCode`
        
    * `Silk.NET.Input.MouseButton` .-> `TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse.MouseButton` (`EngineMouseButton`)
        
    * `Silk.NET.Input.ButtonName` .-> `TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad.GamepadButton`
        
    * `System.Collections.Frozen.FrozenDictionary<TKey, TValue>` (Interne unveränderliche Nachschlagetabellen).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Klassen wurden als statische Dienstleistungsklassen mit unveränderlichen `FrozenDictionary`-Instanzen konzipiert.

**Gründe für das Design:**

* **Kapselung & Sicherheit:** Entkopplung des externen Silk.NET-Backends von den internen API-Abstraktionen der Engine.
    
* **Performance:** Die Nutzung von `FrozenDictionary` ermöglicht schnelle O(1)-Nachschlageoperationen und vermeidet wiederholte Speicherallokationen während der Eingabeverarbeitung.
    

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Wenn eine übergebene backend-spezifische Eingabe nicht im `FrozenDictionary` enthalten ist, schlägt `Map.TryGetValue(...)` fehl und die `Convert`-Methode gibt `null` zurück.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Jeder Konverter baut beim Laden der statischen Klasse über die private Methode `Build()` eine unveränderliche `FrozenDictionary`-Tabelle (`Map`) auf. Die Quellzuordnungen werden über `GetMappings()` als Tupel-Sequenz definiert. Die interne Methode `Convert(...)` verwendet `Map.TryGetValue(...)`, um die Engine-Enums effizient nachzuschlagen.

### ❓ Welche Prozesse führt sie aus?

1. **Build (Initialisierung)**: Beim ersten Zugriff auf die Klasse werden die Mapping-Paare in ein temporäres Dictionary eingefügt und anschließend einmalig als FrozenDictionary eingefroren.
    
2. **Convert (Konvertierung)**: Schlägt einen übergebenen Silk.NET-Schlüssel (`Key`, `MouseButton` oder `ButtonName`) in der internen `Map` nach.
    
* **Was darf sie nicht tätigen?**: Sie darf keine Zustände verändern, keine Instanzen erzeugen und keine Eingabeereignisse selbst abfangen oder verarbeiten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt reine Konvertierungs-Dienstleistungen für das Input-Infrastruktur-System der Engine aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Das Mapping von Silk.NET-Tasten (`Key`) zu `KeyCode`.
        
    * Das Mapping von Silk.NET-Mausknöpfen (`MouseButton`) zu `EngineMouseButton`.
        
    * Das Mapping von Silk.NET-Gamepad-Buttons (`ButtonName`) zu `GamepadButton`.
        
    * Die Bereitstellung allokationsfreier O(1)-Lookups zur Laufzeit.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Auslesen von Hardware-Zuständen oder Abfragen von Eingabegeräten.
        
    * Das Speichern von Eingabezuständen (z. B. gedrückt/losgelassen).
        
    * Die Erzeugung oder Verwaltung von Silk.NET-Input-Geräten.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Silk.NET.Input.Key` (in `SilkNetKeyConverter.Convert`)
        
    * `Silk.NET.Input.MouseButton` (in `SilkNetMouseConverter.Convert`)
        
    * `Silk.NET.Input.ButtonName` (in `SilkNetGamepadConverter.Convert`)
        
* **Output**:
    
    * `KeyCode?`
        
    * `EngineMouseButton?`
        
    * `GamepadButton?`
        
* **Datenfluss**: Backend-Enum-Werte werden per Methodenargument an die statische `Convert`-Methode übergeben, in der `FrozenDictionary`-Map nachgeschlagen und als Nullable Engine-Enum zurückgegeben.

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Thread-Safe**. Da die Zuordnungstabellen in lesegeschützten `FrozenDictionary`-Instanzen gehalten werden und die Konvertierungsmethoden reinen Lesezugriff ohne Seiteneffekte ausführen, sind alle Aufrufe thread-sicher.
    

### ❓ Hat es besondere Performance Regeln?

* Die Lookups arbeiten in O(1)-Zeit.
    
* Speicherallokationen während der Frame-Eingabeverarbeitung werden durch die Vorab-Generierung des `FrozenDictionary` vermieden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Keine besonderen Laufzeitvoraussetzungen; die Initialisierung erfolgt automatisch beim ersten Aufruf über den statischen Konstruktor der Klasse.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Unveränderlichkeit der Mapping-Tabellen nach der Initialisierung.
    
* **Garantie**: Rückgabe von `null`, wenn ein Backend-Input nicht gemappt werden kann.
      
* **Garantie**: Alle erfolgreichen Konvertierungen liefern stets dieselbe Engine-Repräsentation für denselben Silk.NET-Wert.
    

---

## 🩷 Cycle

Nicht relevant.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

* Das Diagramm beschreibt den Datenfluss von Silk.NET Input-Signalen durch die Konverter-Schicht hin zu den Engine-Enums.
    

```mermaid
graph TD
    InputSignal[Silk.NET Input Event] -->|Key / MouseButton / ButtonName| ConvertMethod[Convert Aufruf]
    ConvertMethod -->|O1 Lookup| FrozenMap[FrozenDictionary Map]
    FrozenMap -->|Gefunden| MappedValue[Engine Enum Value]
    FrozenMap -->|Nicht Gefunden| NullValue[null]
````

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    subgraph SilkNET[Silk.NET Input API]
        SilkKey[Silk.NET.Input.Key]
        SilkMouse[Silk.NET.Input.MouseButton]
        SilkGamepad[Silk.NET.Input.ButtonName]
    end

    subgraph Converters[Infrastructure Converters]
        KeyConv[SilkNetKeyConverter]
        MouseConv[SilkNetMouseConverter]
        GamepadConv[SilkNetGamepadConverter]
    end

    subgraph EngineEnums[Engine Abstractions Enums]
        EngineKey[KeyCode]
        EngineMouse[EngineMouseButton]
        EngineGamepad[GamepadButton]
    end

    SilkKey --> KeyConv
    SilkMouse --> MouseConv
    SilkGamepad --> GamepadConv

    KeyConv .-> EngineKey
    MouseConv .-> EngineMouse
    GamepadConv .-> EngineGamepad
```

* **Klassen**:
    
    * `SilkNetKeyConverter`
        
    * `SilkNetMouseConverter`
        
    * `SilkNetGamepadConverter`
        
* **Enums / Typen**:
    
    * `Silk.NET.Input.Key`
        
    * `Silk.NET.Input.MouseButton`
        
    * `Silk.NET.Input.ButtonName`
        
    * `TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard.KeyCode`
        
    * `TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse.MouseButton` (`EngineMouseButton`)
        
    * `TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad.GamepadButton`
        

---
