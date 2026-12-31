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
  - "[[InputMapSet]]"
  - "[[InputSetMapManager]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
Tags:
  - Documentation
  - Module
  - Input
  - ActionMap
---

# 🧠 InputActionMap & IInputActionMap

Die Klasse `InputActionMap` und die zugehörige Schnittstelle `IInputActionMap` bilden den zentralen Verwaltungs- und Auswertungscontainer für eine Gruppe zusammengehöriger Eingabe-Aktionen (`IInputAction`) innerhalb des Input-Systems der Engine. Sie ermöglichen das Registrieren, Suchen, geordnete Evaluieren und Zerstören von Aktionen sowie die Steuerung der Auswertungsreihenfolge über Prioritäten und Erstellungsindizes.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.ActionMap`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Map`
        
* **Verwendete Abstraktionen**:
    
    * `IInputActionMap` (Interface für Eingabe-Aktionskarten)
        
    * `IInputAction` (Interface für logische Eingabe-Aktionen)
        
    * `IInputAnalyzer` (Schnittstelle zur Auswertung von Eingabezuständen)
        
    * `ILogger` (Engine-Protokollierungsdienst)
        

### ❓ Warum existiert diese Klasse?

Die Klasse `InputActionMap` existiert, um logisch zusammengehörige `IInputAction`-Instanzen (wie z. B. Benutzeroberflächen-Steuerung, Spielleiter-Steuerung oder Fahrzeug-Steuerung) zu bündeln und im Kollektiv zu verwalten. Sie stellt sicher, dass Aktionen über ihren eindeutigen Namen adressierbar sind, in einer deterministischen Reihenfolge ausgewertet werden und bei Konsumierung einer Aktion den weiteren Auswertungsprozess innerhalb der Map frühzeitig abbrechen können.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * Instanziiert bei Registrierung konkrete `InputAction`-Objekte.
        
    * Verwaltet interne Kollektionen (`List<IInputAction>` und `Dictionary<string, IInputAction>`).
        
    * Benutzt `ILogger` zur Ausgabe von Diagnose- und Warnmeldungen unter der Kategorie `LogCategory.Input` und dem Kontext `"ActionMap"`.
        
* **Verträge / Schnittstellen**:
    
    * `IInputActionMap` – *Hauptvertrag zur Bereitstellung der Map-Metadaten, Registrierung, Suche, Auswertung und Zerstörung.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IInputActionMap`
Definiert Eigenschaften für Metadaten (`Name`, `Priority`, `CreationIndex`) sowie Methoden zur Aktionsregistrierung (`Register`), Aktionssuche (`GetAction`), Auswertung aller enthaltenen Aktionen (`Evaluate`) und Lebenszyklus-Zerstörung (`Destroy`).

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur kombiniert das **Composite-Muster** mit einer dualen Datenstruktur (`List` und `Dictionary`):

* **Gründe für das Design:**
    
    * **Duale Datenhaltung:** Die `List<IInputAction>` garantiert eine feste, deterministische Auswertungsreihenfolge, während das `Dictionary<string, IInputAction>` schnelle Namensabfragen im O(1)-Bereich ermöglicht.
        
    * **Priorisierung & Determinisierung:** `Priority` und `CreationIndex` bieten dem übergeordneten Input-System klare Metadaten, um mehrere Action Maps geordnet nacheinander auszuführen.
        
    * **Short-Circuit Evaluation:** Bricht die Auswertung sofort ab (`return true`), wenn eine enthaltene Aktion als `Consumed` markiert wurde, um die Durchreichung von Eingaben an nachfolgende Aktionen zu verhindern.
        

#### **Hätte es Alternativen gegeben?**

* Reine Listenstruktur ohne Dictionary: Hätte die Suche nach Aktionsnamen bei vielen Aktionen verlangsamt (O(n)).
    
* Reine Dictionary-Struktur: Hätte keine verlässliche, geordnete Iteration für die Frame-Auswertung garantiert.
    

### ❓ Fehlerverhalten?

* **Parameter-Prüfungen im Konstruktor:**
    
    * Wenn `name` `null`, leer oder ein Whitespace-String ist, wirft der Konstruktor eine `ArgumentException` (`ArgumentException.ThrowIfNullOrWhiteSpace(name)`).
        
    * Wenn `logger` `null` ist, wirft der Konstruktor eine `ArgumentNullException` (`ArgumentNullException.ThrowIfNull(logger)`).
        
* **Parameter-Prüfungen in Methoden:**
    
    * `Register`: Wirft `ArgumentException`, wenn `actionName` ungültig ist. Wirft `InvalidOperationException`, wenn die Map bereits zerstört wurde (`IsDestroyed == true`).
        
    * `GetAction`: Wirft `ArgumentException`, wenn `actionName` ungültig ist. Wirft `KeyNotFoundException`, wenn keine Aktion unter dem Namen registriert ist.
        
    * `Evaluate`: Wirft `ArgumentNullException`, wenn `analyzer` `null` ist. Gibt `false` zurück, wenn die Map bereits zerstört wurde.
        
* **Fehlerbehandlung:** Es werden keine Ausnahmen verschluckt; fehlerhafte Argumente und ungültige Zustände führen zu expliziten Standard-Exceptions.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Nach der Instanziierung nimmt `InputActionMap` über `Register` neue Aktionen auf. Wird ein bereits vorhandener Aktionsname registriert, wird eine Warnung protokolliert und die bestehende Aktion zurückgegeben. Bei Aufruf von `Evaluate` iteriert die Map über alle enthaltenen Aktionen, ruft deren `Evaluate`-Methode mit dem übergebenen `IInputAnalyzer` auf und prüft die `Consumed`-Eigenschaft. Wenn `Destroy` aufgerufen wird, setzt die Map alle inneren Aktionen zurück, leert die Kollektionen und sperrt weitere Schreibzugriffe.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Validiert `name` und `logger`, speichert Metadaten (`Priority`, `CreationIndex`) und protokolliert die Erstellung.
    
2. **Registrierung (`Register`):** Prüft den Zerstörungszustand, sucht im Lookup nach existierenden Aktionen (Warnung bei Duplikaten) oder erzeugt eine neue `InputAction`, fügt sie der Liste und dem Dictionary hinzu und gibt sie zurück.
    
3. **Aktionsabfrage (`GetAction`):** Ruft registrierte Aktionen über den Namen aus dem Lookup ab oder wirft eine `KeyNotFoundException`.
    
4. **Auswertung (`Evaluate`):** Prüft den `IsDestroyed`-Status. Iteriert sequentiell durch die Liste der Aktionen, evaluiert diese via `analyzer` und bricht mit `return true` ab, sobald eine Aktion `Consumed == true` meldet.
    
5. **Zerstörung (`Destroy`):** Setzt bei nicht-zerstörten Maps alle Aktionen via `Reset()` zurück, leert Liste sowie Lookup, setzt `IsDestroyed = true` und protokolliert den Vorgang. Mehrfache Aufrufe bleiben wirkungslos.
    
* **Was darf sie nicht tätigen?**: Sie darf nach der Zerstörung (`IsDestroyed == true`) keine neuen Aktionen mehr registrieren. Sie darf keine Hardware-Eingaben direkt ohne den `IInputAnalyzer` auswerten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie aggregiert und koordiniert Aktionen für übergeordnete Input-Subsysteme (z. B. einen Input-Manager).
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Eindeutige Speicherung und Zuordnung von `IInputAction`-Instanzen per Name.
        
    * Bereitstellung von Sortierungs-Metadaten (`Priority`, `CreationIndex`).
        
    * Geordnete, sequentielle Auswertung der enthaltenen Aktionen.
        
    * Vorzeitiges Abbrechen der Auswertung bei Konsumierung von Eingaben.
        
    * Lebenszyklus-Verwaltung und Bereinigung der eigenen Aktionen bei Zerstörung.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete Auswertungslogik der einzelnen Bindings innerhalb einer Aktion.
        
    * Die globale Sortierung mehrerer Action Maps untereinander.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Konfiguration im Konstruktor: `name` (`string`), `priority` (`int`), `creationIndex` (`ulong`), `logger` (`ILogger`).
        
    * Registrierungsdaten: `actionName` (`string`), `actionType` (`InputActionType`).
        
    * Auswertungskontext: `IInputAnalyzer analyzer`.
        
* **Output**:
    
    * `IInputAction`-Instanzen bei `Register` und `GetAction`.
        
    * `bool`-Rückgabewert bei `Evaluate` (`true`, wenn eine Aktion konsumiert wurde, sonst `false`).
        
* **Datenfluss**: `Evaluate` erhält den `IInputAnalyzer` und reicht ihn sequentiell an die `Evaluate`-Methoden der enthaltenen `IInputAction`-Objekte weiter. Sobald eine Aktion `Consumed = true` signalisiert, liefert die Map `true` an den Aufrufer zurück.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**. Weder die Kollektionszugriffe (`List`, `Dictionary`) noch der Zerstörungsstatus sind intern synchronisiert.
    
* **Warum ist dieses Verhalten so?**: Das Registrieren und Evaluieren von Aktionskarten erfolgt im Engine-Main-Thread während des deterministischen Update-Lifecycles.
    

### ❓ Hat es besondere Performance Regeln?

* Vorallokierte Kollektionen mit Kapazität `16` (`new(16)`), um Speicherreallokationen bei typischen Map-Größen zu vermeiden.
    
* O(1)-Zugriff bei der Aktionssuche via `Dictionary`.
    
* Early-Exit-Schleife in `Evaluate`, sobald eine Aktion konsumiert wurde.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Gültige `name`- und `logger`-Parameter müssen beim Erzeugen übergeben werden.
    
* Die Map darf nicht zerstört sein, um Modifikationen durchführen zu können.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: `Name` ist niemals `null` oder leer. Die enthaltenen Listen- und Dictionary-Instanzen sind niemals `null`. Nach Aufruf von `Destroy()` ist `IsDestroyed` garantiert `true`.
    
* **Invarianten**:
    
    * Jeder Aktionsname ist innerhalb einer `InputActionMap` eindeutig.
        
    * Die Reihenfolge in der Liste entspricht exakt der Registrierungsreihenfolge der Aktionen.
        
* **Regeln**: Ein Aufruf von `Register` bei bereits zerstörter Map führt ausnahmslos zu einer `InvalidOperationException`.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Lebenszyklus der Map umfasst:
    
    1. Instanziierung & Initialisierung (`Name`, `Priority`, `CreationIndex`).
        
    2. Registrierung von Aktionen (`Register`).
        
    3. Wiederholte Evaluation pro Frame (`Evaluate`).
        
    4. Endgültige Zerstörung (`Destroy`).
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie dient als containerbasierter Verteiler, der im Frame-Update die Evaluation geordnet an die Aktionen weiterreicht und am Ende des System-Lifecycles alle Ressourcen geordnet freigibt.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `Evaluate` nicht aufgerufen, werden die enthaltenen Aktionen nicht aktualisiert. Wird `Destroy` beim Entfernen der Map nicht aufgerufen, verbleiben die Aktionen im Speicher und behalten ihren letzten Laufzeitzustand.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Ablauf der Aktionsauswertung und das Early-Exit-Verhalten bei Konsumierung:

```mermaid
graph LR
    Input[Input Loop / Manager] -->|Evaluate| Map[InputActionMap.Evaluate]
    
    subgraph Action Loop
        Map -->|Action 1| Act1[InputAction.Evaluate]
        Act1 -->|Consumed == false| Act2[InputAction.Evaluate]
        Act2 -->|Consumed == true| ShortCircuit[Short-Circuit Exit]
    end
    
    ShortCircuit -->|return true| Input
    Act1 -->|All false| ReturnFalse[return false]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IInputActionMap {
        <<interface>>
    }
    
    class InputActionMap
    
    class ILogger {
        <<interface>>
    }
    
    class IInputAnalyzer {
        <<interface>>
    }
    
    class IInputAction {
        <<interface>>
    }
    
    class InputAction
    
    IInputActionMap <|.. InputActionMap
    
    InputActionMap --> ILogger : protokolliert über
    InputActionMap --> IInputAnalyzer : verwendet zur Auswertung
    
    InputActionMap *-- InputAction : erzeugt & verwaltet
    IInputAction <|.. InputAction
```

* **Interfaces**:
    
    * `IInputActionMap`
        
    * `IInputAction`
        
    * `IInputAnalyzer`
        
    * `ILogger`
        
* **Enums**:
    
    * `InputActionType`
        
    * `LogCategory`
        
* **Klassen**:
    
    * `InputActionMap`
        
    * `InputAction`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger`
        
    * `TKingEngine.Modules.Input.Action`
        
    * `TKingEngine.Modules.Input.Analyzer`
        

---

## 📄 Weitere relevante Dokumentation

* `IInputActionMap` API-Spezifikation
    
* `IInputAction` Dokumentation
    
* Engine Input Execution & Priority Pipeline
    

---
