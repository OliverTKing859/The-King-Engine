---
Datum: 30.07.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputChord]]"
  - "[[InputDeviceManager]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
Tags:
  - Documentation
  - Module
  - Input
  - Registry
---

# 🧠 InputRegistry & IInputRegistry

Die Klasse `InputRegistry` und das zugehörige Interface `IInputRegistry` bilden die zentrale Verwaltungseinheit für Input Action Maps, deren Actions und Bindings sowie die Kontextsteuerung und Ausführungsreihenfolge während der Laufzeitverarbeitung innerhalb der Engine.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.Registry`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Registry`
        
* **Verwendete Abstraktionen**: `IInputRegistry`
    

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentraler Registrierungs-, Koordinations- und Ausführungspunkt für das gesamte Action-basierte Input-System. Sie ermöglicht das dynamische Erstellen und Verwalten von `IInputActionMap`-Instanzen, das Zuweisen verschiedener Bindings (Tastatur, Maus, Gamepad) an Actions, die Priorisierung von Action-Maps sowie das Filtern und Verarbeiten aktiver Maps zur Laufzeit mittels eines Whitelist-Mechanismus.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputRegistry` – *Hauptvertrag zur Bereitstellung der Map-Verwaltung, Registrierung von Actions und Bindings, Whitelist-Steuerung und Laufzeitverarbeitung.*
        
* **Klassenabhängigkeiten**:
    
    * `InputActionMap` – *Wird von `InputRegistry` direkt im `CreateMap`-Aufruf instanziiert und verwaltet.*
        
    * `ILogger` – *Wird im Konstruktor injiziert und für Diagnose- sowie Statusmeldungen verwendet.*
        
    * `IInputAnalyzer` – *Wird der `Process`-Methode zur Evaluation der Maps übergeben.*
        
    * `IInputAction` – *Wird über Maps aufgelöst und für das Hinzufügen von Bindings (`AddKey`, `AddMouse`, `AddGamepad`, `AddAxis`) verwendet.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IInputRegistry`
Definiert den zentralen Vertrag für die Erstellung und Abfrage von `IInputActionMap`, das Registrieren von `IInputAction`, das Zuweisen von Hardware-Bindings, das Einschränken der Ausführung via Whitelist sowie die Methoden `Process()` und `Clear()`.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das **Registry- und Strategy-Muster**: Sämtliche Input-Zuordnungen werden in einer zentralen Registry verwaltet, während die Laufzeitauswertung deterministisch nach Prioritäten sortiert und an die jeweiligen Maps delegiert wird.

* **Gründe für das Design:**
    
    * **Zentrale Verwaltung & Kapselung:** Entwickler und Subsysteme müssen nicht einzelne Maps manuell verwalten, sondern steuern Erstellung, Whitelisting und Ausführung über eine einzige Instanz.
        
    * **Caching & Performance:** Durch die Speicherung in `maps` (Dictionary mit `StringComparer.Ordinal`) und das verzögerte Neu-Sortieren (`RebuildSortedMaps` via `dirty`-Flag) wird unnötiger Overhead in Hot-Loops vermieden.
        
    * **Deterministisches Evaluation-Ordering:** Maps werden nach Priorität absteigend und bei gleicher Priorität nach Erstellungsreihenfolge (`creationCounter`) sortiert.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn die übergebene `ILogger`-Instanz `null` ist, wirft die Klasse eine `ArgumentNullException` (`ArgumentNullException.ThrowIfNull(logger)`).
    
* **Validierung von Identifikatoren:** Methoden mit Bezeichner-Parametern (`name`, `mapName`, `actionName`) werfen eine `ArgumentException` (`ArgumentException.ThrowIfNullOrWhiteSpace`), falls diese `null`, leer oder nur aus Whitespace bestehen.
    
* **Abfrage nicht existierender Maps:** `GetMap()` wirft eine `KeyNotFoundException`, wenn eine angeforderte Map nicht existiert.
    
* **Binding-Zuweisung an fehlende Actions:** `GetRequiredAction()` wirft eine `InvalidOperationException`, wenn eine Action nicht in der angegebenen Map existiert.
    
* **Whitelist-Validierung:** `SetMapWhitelist()` wirft eine `ArgumentNullException` bei `null`-Listen sowie eine `InvalidOperationException`, wenn versucht wird, eine nicht registrierte Map auf die Whitelist zu setzen.
    
* **Process-Validierung:** `Process()` wirft eine `ArgumentNullException`, wenn der übergebene `IInputAnalyzer` `null` ist.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`InputRegistry` speichert registrierte Action-Maps in einem Dictionary (`maps`). Beim Erzeugen einer neuen Map wird ein `dirty`-Flag gesetzt und die Map mit einer fortlaufenden `creationCounter`-Id versehen. Beim Aufruf von `Process()` prüft die Klasse das `dirty`-Flag; ist es gesetzt, wird die Liste `sortedMaps` nach Priorität und Erstellungsindex neu sortiert. Anschließend iteriert `Process()` über `sortedMaps`, ignoriert nicht-whitelisted Maps und bricht die Iteration ab, sobald eine Map bei `map.Evaluate(analyzer)` `true` zurückgibt.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Validiert den `ILogger` und initialisiert interne Datenstrukturen (`maps`, `sortedMaps`, `mapWhitelist`).
    
2. **Map Management (CreateMap / GetMap):** Erstellt Instanzen von `InputActionMap` oder liefert bestehende zurück. Macht bei Neu-Erstellung den Cache ungültig (`dirty = true`).
    
3. **Action & Binding Delegation:** Registriert Actions über die jeweilige Map und stellt Helper (`AddKey`, `AddMouse`, `AddGamepad`, `AddAxis`) bereit, die Ziel-Actions auflösen und Bindings an diese weiterleiten.
    
4. **Whitelist Management (SetMapWhitelist):** Validiert alle übergebenen Map-Namen auf Existenz und ersetzt den aktuellen Inhalt von `mapWhitelist`.
    
5. **Runtime Processing (Process):** Sortiert bei Bedarf die Maps neu (`RebuildSortedMaps`) und wertet whitelisted Maps sequentiell aus.
    
6. **Lifecycle Cleanup (Clear):** Ruft `Destroy()` auf allen verbleibenden Maps auf und leert die internen Sammlungen.
    
* **Was darf sie nicht tätigen?**: Sie darf Eingabezustände der Hardware nicht selbst auslesen oder interpretieren; dies obliegt dem `IInputAnalyzer` und den einzelnen `IInputAction`-Instanzen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie übernimmt die zentrale Organisations- und Ablaufsteuerung für das gesamte Input-Action-System der Engine.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung und Verwaltung aller `IInputActionMap`-Instanzen nach eindeutigen Namen.
        
    * Sortierung und Caching der Auswertungsreihenfolge basierend auf Priorität und Erstellungszeitpunkt.
        
    * Verwaltung der aktiven Whitelist für die Laufzeitauswertung.
        
    * Weiterleitung von Binding-Registrierungen an die entsprechenden Actions.
        
    * Sequentielle Ausführung der Map-Evaluation während `Process`.
        
    * Bereinigung und Zerstörung von Maps im Lifecycle-Schritt `Clear`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Erkennung oder Erfassung von rohen Betriebssystem-Eingaben.
        
    * Die konkrete Auswertungslogik einzelner Actions oder Bindings.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` via Konstruktor.
        
    * Map- und Action-Bezeichner (`string`), Prioritäten (`int`), Action-Typen (`InputActionType`).
        
    * Binding-Daten: `KeyCode[]`, `MouseButton[]`, `GamepadButton[]`, `GamepadAxis`.
        
    * Filterlisten: `IReadOnlyList<string> mapNames`.
        
    * `IInputAnalyzer analyzer` im `Process`-Aufruf.
        
* **Output**:
    
    * `IInputActionMap`-Instanzen über `CreateMap` und `GetMap`.
        
    * `IInputAction`-Instanzen über `RegisterAction` und `GetAction`.
        
* **Datenfluss**: Parameter und Bindings fließen über die Methoden der Registry ein und werden direkt an die betroffenen `InputActionMap`- und `InputAction`-Instanzen weitergereicht. Bei `Process` fließt der `IInputAnalyzer` durch die whitelisted Maps zur Auswertung.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**. Es sind keine internen Synchronisationsmechanismen (z. B. Locks oder thread-sichere Collections) vorhanden.
    
* **Warum ist dieses Verhalten so?**: Registrierung und Ausführung von Input-Actions finden im Engine-Lifecycle deterministisch auf dem Haupt-/Frame-Thread statt.
    

### ❓ Hat es besondere Performance Regeln?

* Das Nachsortieren der Maps erfolgt verzögert über ein `dirty`-Flag und wird nur ausgeführt, wenn neue Maps hinzukommen.
    
* Namensvergleiche nutzen `StringComparer.Ordinal`, um String-Allokationen und Kultur-abhängige Vergleiche zu vermeiden.
    
* Die Methode `GetAction` ist als Registry-Lookup gedacht und sollte nicht innerhalb von Hot-Loops aufgerufen werden; Referenzen auf `IInputAction` sollten stattdessen lokal gehalten werden.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Eine gültige `ILogger`-Instanz muss beim Erzeugen der Klasse an den Konstruktor übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Maps in `sortedMaps` sind bei der Verarbeitung stets korrekt nach Priorität (absteigend) und Erstellungsindex (aufsteigend) sortiert. `CreateMap` erzeugt keine Duplikate, sondern liefert existierende Maps zurück.
    
* **Invarianten**: Alle Einträge in `mapWhitelist` verweisen ausnahmslos auf tatsächlich registrierte Maps in `maps`.
    
* **Regeln**: Es dürfen nur existierende Maps in die Whitelist aufgenommen werden.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Cycle umfasst:
    
    1. Registrierungsphase (Erstellen von Maps, Actions und Bindings vor/während des Setups).
        
    2. Konfigurierungsphase (`SetMapWhitelist` zur Aktivierung spezifischer Maps).
        
    3. Frame-Cycle (`Process(analyzer)` wird pro Frame aufgerufen).
        
    4. Cleanup-Phase (`Clear()` beim Herunterfahren oder Szenenwechsel).
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt in der Laufzeitphase sicher, dass pro Frame alle aktiven (whitelisted) Maps in der korrekten Prioritätsreihenfolge ausgewertet werden.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `Process()` im Frame-Cycle nicht aufgerufen, findet keine Auswertung der Input-Actions statt. Das System reagiert nicht auf Benutzereingaben, und Action-Zustände werden nicht aktualisiert.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Ablauf der Registrierung, Whitelist-Filterung und Auswertung in `InputRegistry`:

```mermaid
graph LR
    Setup[Engine Setup / Config] -->|CreateMap / AddKey...| Reg[InputRegistry]
    Setup -->|SetMapWhitelist| Whitelist[mapWhitelist]
    
    Frame[Frame Processing] -->|"Process (analyzer)"| Reg
    
    subgraph Execution Pipeline
        Reg -->|1. Check dirty| Rebuild[RebuildSortedMaps]
        Reg -->|2. Filter| Whitelist
        Reg -->|3. Evaluate in Priority Order| Map[IInputActionMap]
        Map -->|Evaluate| Action[IInputAction]
    end
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram

    class IInputRegistry {
        <<interface>>
    }
    
    class InputRegistry
    
    class IInputActionMap {
        <<interface>>
    }
    
    class InputActionMap
    
    class IInputAction {
        <<interface>>
    }
    
    class IInputAnalyzer {
        <<interface>>
    }
    
    class ILogger {
        <<interface>>
    }
    
    IInputRegistry <|.. InputRegistry
    
    InputRegistry --> InputActionMap : erzeugt & verwaltet
    InputActionMap ..|> IInputActionMap
    
    InputRegistry --> ILogger : verwendet
    InputRegistry --> IInputAnalyzer : evaluiert via
    InputRegistry --> IInputAction : delegiert Bindings an
```

* **Interfaces**:
    
    * `IInputRegistry`
        
    * `IInputActionMap`
        
    * `IInputAction`
        
    * `IInputAnalyzer`
        
    * `ILogger`
        
* **Enums**:
    
    * `InputActionType`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
    * `LogCategory`
        
* **Klassen**:
        
    * `InputRegistry`
        
    * `InputActionMap`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger`
        
    * `TKingEngine.Modules.Input`
        

---

## 📄 Weitere relevante Dokumentation

* `IInputRegistry` API-Dokumentation
    
* Engine Input Architecture & Action Mapping Specification
    

---
