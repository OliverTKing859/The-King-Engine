---
Datum: 29.08.2026
Siehe auch:
  - "[[InputActionMap]]"
  - "[[InputMapSet]]"
Tags:
  - Documentation
  - Module
  - Input
  - ActionMap
  - Manager
---

# 🧠 InputMapSetManager & IInputMapSetManager

Die Klasse `InputMapSetManager` und die zugehörige Schnittstelle `IInputMapSetManager` dienen als zentrale Verwaltung und Steuerungseinheit für Eingabekontexte (`IInputMapSet`). Sie verwalten die Registrierung von Context-Definitionen über typsichere `InputMapSetHandle`-Instanzen und aktivieren diese, indem die zugrunde liegende Whitelist der erlaubten `IInputActionMap`-Namen an die `IInputRegistry` übergeben wird.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: `TKingEngine.Modules.Input.ActionMap.Set.Manager`
    
* **Verwendete Abstraktionen**:
    
    * `IInputMapSetManager` (Schnittstelle zur Kontextverwaltung)
        
    * `IInputMapSet` (Schnittstelle für Eingabekontexte)
        
    * `InputMapSetHandle` (Typsicherer Bezeichner für Eingabekontexte)
        
    * `IInputRegistry` (Zentrales Register zur Verwaltung und Whitelist-Anwendung von Action Maps)
        
    * `ILogger` (Engine-Protokollierungsdienst)
        

### ❓ Warum existiert diese Klasse?

Der `InputMapSetManager` existiert, um das Wechseln ganzer Eingabeszenarien (z. B. Wechsel vom Gameplay ins Hauptmenü oder in ein Fahrzeug) zentral zu koordinieren. Anstatt einzelne Action Maps manuell zu aktivieren oder zu deaktivieren, ermöglicht der Manager die Registrierung fester Context-Sets. Bei der Aktivierung eines Sets wird der alte Eingabezustand vollständig durch den neuen Kontext ersetzt, indem die Whitelist in der `IInputRegistry` aktualisiert wird.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * Verwendet `InputMapSet` zur Erzeugung und Speicherung registrierter Contexts.
        
    * Verwaltet ein `Dictionary<InputMapSetHandle, IInputMapSet>` als internen Speicher.
        
    * Benutzt `IInputRegistry` zur Verifizierung existierender Map-Namen sowie zur Anwendung der Whitelist.
        
    * Benutzt `ILogger` zur Protokollierung von Warnungen, Fehlern und Debug-Informationen unter der Kategorie `LogCategory.Input` und dem Kontext `"ContextManager"`.
        
* **Verträge / Schnittstellen**:
    
    * `IInputMapSetManager` – *Hauptvertrag zur Registrierung, Aktivierung und Abfrage von Eingabekontexten.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IInputMapSetManager`
Definiert die Eigenschaft `CurrentMapSet` für den aktuell aktiven Kontext sowie die Methoden `RegisterMapSet` zur Registrierung von Maps über Handles und `SetActiveMapSet` zur Umschaltung des aktiven Kontexts.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur baut auf eine **Manager-Registry-Entkopplung** und strikte **Referenzvalidierung**:

* **Gründe für das Design:**
    
    * **Entkopplung der Speicherung:** Der Manager speichert nicht die `IInputActionMap`-Objekte selbst, sondern nur die Context-Definitionen (`IInputMapSet`). Die Verwaltung und tatsächliche Auswertung der Maps obliegt der `IInputRegistry`.
        
    * **Frühzeitige Validierung (Fail-Fast):** Bei der Registrierung wird sofort über `registry.GetMap(mapName)` geprüft, ob alle angegebenen Action Maps im System existieren. Fehlt eine Map, bricht die Registrierung mit einer `InvalidOperationException` und einer Log-Fehlermeldung ab.
        
    * **Atomic Context Switch:** Die Methode `SetActiveMapSet` ersetzt den gesamten Zustand auf einmal, wodurch unvollständige oder verfälschte Eingabezustände vermieden werden.
        

#### **Hätte es Alternativen gegeben?**

* Manuelles Ein-/Ausschalten einzelner Action Maps: Wäre fehleranfällig gewesen, da vergessene Maps beim Szenenwechsel zu fehlerhaften Eingaben geführt hätten.
    
* Dynamische Registrierung ohne Vorab-Validierung: Hätte erst zur Laufzeit bei der Auswertung zu schwer nachvollziehbaren Fehlern geführt.
    

### ❓ Fehlerverhalten?

* **Parameter-Prüfungen:**
    
    * `RegisterMapSet`: Wirft eine `ArgumentNullException`, wenn `mapNames` `null` ist. Wirft eine `ArgumentException`, wenn einer der Map-Namen `null`, leer oder ein Whitespace-String ist.
        
    * `RegisterMapSet`: Wirft eine `InvalidOperationException`, wenn ein angegebener `mapName` nicht in der `IInputRegistry` registriert ist.
        
* **Fehlerbehandlung & Logging:**
    
    * Bereits registrierte Handles in `RegisterMapSet` werden abgefangen, protokollieren eine Warnung (`logger.Warn`) und brechen ohne Fehler ab.
        
    * Nicht gefundene Handles in `SetActiveMapSet` protokollieren eine Warnung (`logger.Warn`) und lassen den aktuellen Kontext unverändert.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `InputMapSetManager` wird mit einer `IInputRegistry` und einem `ILogger` instanziiert. Über `RegisterMapSet` nimmt er ein `InputMapSetHandle` und eine Liste von Map-Namen entgegen, validiert diese gegen das Registry-System, erstellt eine `InputMapSet`-Instanz und speichert diese im Wörterbuch. Bei Aufruf von `SetActiveMapSet` schlägt er die Instanz nach, übergibt deren `MapNames` als Whitelist an das `IInputRegistry`-System und setzt `CurrentMapSet`.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Speichert die Abhängigkeiten `registry` und `logger`.
    
2. **Kontext-Registrierung (`RegisterMapSet`):**
    
    * Prüft `mapNames` auf `null`.
        
    * Prüft, ob das `handle` bereits im `sets`-Dictionary existiert (falls ja: `logger.Warn` & Early Return).
        
    * Iteriert über alle Map-Namen, prüft diese auf Gültigkeit und schlägt sie in `registry.GetMap(mapName)` nach. Bei unvollständigen Maps: `logger.Error` & `InvalidOperationException`.
        
    * Erzeugt eine neue `InputMapSet`-Instanz mit `handle.Name`.
        
    * Fügt die Instanz in das Dictionary ein und gibt eine Debug-Meldung aus.
        
3. **Kontext-Aktivierung (`SetActiveMapSet`):**
    
    * Versucht, den Kontext zum übergebenen `handle` aus dem Dictionary abzurufen.
        
    * Falls nicht gefunden: Protokolliert eine Warnung (`logger.Warn`) und bricht ab.
        
    * Wendet die Whitelist via `registry.SetMapWhitelist(set.MapNames)` an.
        
    * Aktualisiert die Eigenschaft `CurrentMapSet`.
        
    * Protokolliert die Änderung via `logger.Debug`.
        

* **Was darf sie nicht tätigen?**: Sie darf nicht direkt Eingaben auswerten, Bindings verwalten oder Maps außerhalb der Registry-Whitelist aktivieren/deaktivieren.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie koordiniert die High-Level-Kontextsteuerung für das gesamte Input-Subsystem.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Registrierung und Zuordnung von `IInputMapSet`-Definitionen zu `InputMapSetHandle`-Instanzen.
        
    * Validierung referenzierter Action-Map-Namen gegen die `IInputRegistry`.
        
    * Steuerung des aktiven Eingabekontexts und Aktualisierung der Whitelist im Registry-System.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Erzeugung, Speicherung und Lifecycle-Verwaltung der `IInputActionMap`-Objekte selbst.
        
    * Frame-basierte Evaluierung von Eingaben.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Konstruktor: `IInputRegistry registry`, `ILogger logger`.
        
    * `RegisterMapSet`: `InputMapSetHandle handle`, `params string[] mapNames`.
        
    * `SetActiveMapSet`: `InputMapSetHandle handle`.
        
* **Output**:
    
    * Property `CurrentMapSet`: `IInputMapSet` (oder `null`, wenn kein Kontext aktiv ist).
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Das Wörterbuch `Dictionary<InputMapSetHandle, IInputMapSet>` sowie der Zugriff auf die `IInputRegistry` sind nicht intern synchronisiert. Registrierungen und Wechsel finden sequentiell auf dem Main-Thread während der Initialisierungs- oder Lifecycle-Phase statt.
    

### ❓ Hat es besondere Performance Regeln?

* Vernachlässigbare Overheads beim Wechseln von Kontexten (O(1)-Dictionary-Lookup gefolgt vom Setzen der Whitelist in der Registry).
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Die `IInputRegistry` muss bereits die erforderlichen `IInputActionMap`-Instanzen geladen/registriert haben, bevor ein `InputMapSet` registriert werden kann, das auf diese verweist.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**:
    
    * Alle erfolgreich registrierten Contexts verweisen garantiert nur auf Maps, die zum Zeitpunkt der Registrierung in der `IInputRegistry` existierten.
        
    * `CurrentMapSet` entspricht nach Aufruf von `SetActiveMapSet` immer dem zuletzt erfolgreich geladenen Kontext.
        
* **Invarianten**:
    
    * Ein `InputMapSetHandle` kann nicht doppelt registriert werden; erneute Registrierungsversuche werden verworfen.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. Instanziierung beim Start des Input-Moduls mit `IInputRegistry` und `ILogger`.
    
2. Registrierungsphase: Registrieren aller Anwendungs-Kontexte (`RegisterMapSet`) z. B. beim Bootstrapping.
    
3. Laufzeitphase: Dynamisches Wechseln des aktiven Kontexts (`SetActiveMapSet`) bei Zustandsänderungen der Anwendung (z. B. UI öffnen).
    
4. Passiver Zustand: Bereitstellung von `CurrentMapSet` für Diagnose- oder Abfragezwecke.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Ablauf einer Kontext-Registrierung und anschließenden Aktivierung:

```mermaid
graph TD
    Client[Game / UI Code] -->|1. RegisterMapSet| Manager[InputMapSetManager]
    Manager -->|2. GetMap check| Registry[IInputRegistry]

    Registry --> Check{Map vorhanden?}

    Check -->|Nein| ManagerError[InvalidOperationException]
    ManagerError --> Error[Throw Exception]

    Check -->|Ja| Map[IInputActionMap]
    Map --> ManagerStore[InputMapSetManager]
    ManagerStore -->|3b. Store| Dict[(sets Dictionary)]

    Client -->|4. SetActiveMapSet| Manager
    Manager -->|5. Lookup Handle| Dict
    Dict -->|IInputMapSet| Manager
    Manager -->|6. SetMapWhitelist| Registry
    Manager -->|7. Update| Current[CurrentMapSet]
```

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IInputMapSetManager {
        <<interface>>
    }
    
    class InputMapSetManager
    
    class IInputRegistry {
        <<interface>>
    }
    
    class ILogger {
        <<interface>>
    }
    
    class InputMapSetHandle
    
    class IInputMapSet {
        <<interface>>
    }
    
    class InputMapSet
    
    IInputMapSetManager <|.. InputMapSetManager
    
    InputMapSetManager --> IInputRegistry : verwendet
    InputMapSetManager --> ILogger : protokolliert über
    
    InputMapSetManager --> InputMapSetHandle : verwendet als Key
    InputMapSetManager *-- InputMapSet : erzeugt & speichert
    
    IInputMapSet <|.. InputMapSet
```

* **Interfaces**:
    
    * `IInputMapSetManager`
        
    * `IInputMapSet`
        
    * `IInputRegistry`
        
    * `ILogger`
        
* **Structs / Handles**:
    
    * `InputMapSetHandle`
        
* **Klassen**:
    
    * `InputMapSetManager`
        
    * `InputMapSet`
        

## 📄 Weitere relevante Dokumentation

* `IInputMapSetManager` API-Spezifikation
    
* `IInputMapSet` & `InputMapSet` Dokumentation
    
* `IInputRegistry` System-Dokumentation
    

---
