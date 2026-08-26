---
Datum: 30.07.2026
Aktualisiert: 13.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputDevice]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputSetMaps]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# 📜 Input-Registry & Input-Context Management

Die `InputRegistry` bildet eine **interne Verwaltungs- und Verarbeitungskomponente** des Input-Moduls der TKingEngine.

Sie verwaltet registrierte `InputMaps`, stellt deren Auflösung bereit und führt deren deterministische Frame-Auswertung durch.

Zusätzlich verwaltet die Registry die aktuell gültige **Action-Map-Whitelist**, welche durch das ausgewählte `InputMapContext` vorgegeben wird.

Die Registry selbst stellt dabei **keine direkte Public API des Input-Systems** dar.

Die öffentliche API ist stattdessen in spezialisierte Verträge aufgeteilt:

* `IInputCreateMap` – öffentliche Schnittstelle zur Erstellung und Konfiguration von Action-Maps.
    
* `IInputContext` – öffentliche Schnittstelle zur Registrierung und Auswahl von Input-Contexts.
    
* `IInputMapContextService` – Servicevertrag zur Abfrage des aktuell ausgewählten Contexts.
    

Die interne `IInputRegistry` abstrahiert dagegen die Infrastruktur, die zur eigentlichen Verarbeitung des Input-Systems benötigt wird.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.API`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Registry`
        

### ❓ Warum existiert diese Klasse?

Die `InputRegistry` existiert als zentrale Verwaltungseinheit für alle registrierten `InputActionMaps`.

Sie kapselt deren Speicherung und stellt eine einheitliche Zugriffsschicht für:

* Speicherung registrierter Action-Maps.
    
* Auflösung von Action-Maps.
    
* Auflösung einzelner `InputAction`-Instanzen.
    
* Deterministische Priorisierung der Action-Maps.
    
* Verwaltung der aktuell zugelassenen Action-Maps.
    
* Frame-basierte Evaluation der zugelassenen Action-Maps.
    
* Bereinigung und Zerstörung der registrierten Maps.
    

Die Registry kapselt damit die **interne Verwaltung und Verarbeitung** des Input-Systems.

Die Entscheidung, welche Maps aktuell aktiv sein dürfen, wird dagegen nicht durch einzelne Maps selbst getroffen. Diese Information wird über den ausgewählten Input-Context als Whitelist an die Registry weitergegeben.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputRegistry` – Öffentlicher Vertrag für Erstellung und Auflösung von Action-Maps.
        
    * `IInputActionMaps` – Abstraktion einer registrierten Action-Map.
        
* **Klassen / Komponenten**:
    
    * `InputActionMaps` – Konkrete Implementierung einer Action-Map, die von der Registry erstellt und verwaltet wird.
        
    * `InputAction` – Wird über eine registrierte Action-Map aufgelöst.
        
    * `InputAnalyzer` – Liefert den aktuellen Hardware-Input-Zustand für die Frame-Auswertung.
        
* **Klasseneigenschaften**:
    
    * `InputRegistry`: `sealed` (Kann nicht vererbt werden).
    
    * `InputRegistry` implementiert `IInputRegistry`.
        

### ❓ Warum wurde diese Architektur entschieden?

Die Registry wurde bewusst als **interne Infrastrukturkomponente** von der öffentlichen Input-API getrennt.

Eine einzige große `IInputRegistry`-Schnittstelle würde sowohl interne Engine-Funktionen als auch tatsächlich vom Game benötigte Funktionen nach außen abstrahieren.

Das würde eine unnötig große Public API erzeugen.
Stattdessen werden die Fähigkeiten nach ihrer tatsächlichen Sichtbarkeit getrennt.

Dadurch besitzt das Game nur Zugriff auf die Funktionen, die es tatsächlich benötigt.

**Architektonische Vorteile:**

* **Kleinere Public API:** Interne Registry-Funktionen werden nicht unnötig nach außen exponiert.
    
* **Klare Verantwortungen:** Erstellung, Context-Steuerung und interne Verarbeitung sind getrennt.
    
* **Geringere Kopplung:** Das Game muss die interne Registry-Struktur nicht kennen.
    
* **Bessere Evolvierbarkeit:** Interne Registry-Implementierungen können verändert werden, ohne die Public API entsprechend erweitern zu müssen.
    
* **Kapselung:** Die Input-Verarbeitung bleibt vollständig innerhalb des Input-Moduls.
    

**Alternative:**

Eine vollständige Sortierung der Maps innerhalb jedes `Process`-Aufrufs wäre möglich, würde jedoch unnötige Arbeit im Engine-Update-Loop verursachen.

### ❓ Fehlerverhalten?

Die Registry verwendet für ungültige Argumente Exceptions und für reguläre Zustandsinformationen Logging.

* `CreateMap`, `GetMap` und `GetAction` validieren ihre String-Parameter.
    
* `Process` validiert die übergebene `InputAnalyzer`-Instanz.
    
* Bei ungültigen Argumenten werden die entsprechenden Argument-Exceptions ausgelöst.
    
* Wird eine Action-Map mit einem bereits registrierten Namen erneut erstellt, wird keine Exception ausgelöst. Stattdessen wird eine Warnung geloggt und die bereits vorhandene Instanz zurückgegeben.
    
* Wird eine Map oder Action nicht gefunden, wird `null` zurückgegeben.
    
* `InputRegistry` enthält keine `try-catch`-Blöcke zur Unterdrückung oder Weiterleitung von Exceptions.
    

Die Registry verwendet Exceptions für ungültige Argumente und ungültige interne Zustände.

* `CreateMap()` validiert den Map-Namen.
    
* `GetMap()` validiert den Map-Namen.
    
* `GetAction()` validiert Map- und Action-Namen.
    
* `SetMapWhitelist()` validiert die übergebene Map-Liste.
    
* `Process()` validiert den übergebenen `InputAnalyzer`.
    
* Wird eine unbekannte Map in `SetMapWhitelist()` angegeben, wird ein Fehler geloggt und eine `InvalidOperationException` ausgelöst.
    
* Wird eine bereits vorhandene Map erneut erstellt, wird die bestehende Instanz zurückgegeben und eine Warnung geloggt.
    
* Wird eine Map oder Action nicht gefunden, wird `null` zurückgegeben.
    
* `InputRegistry` enthält keine `try-catch`-Blöcke zur Unterdrückung von Exceptions.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die `InputRegistry` verwaltet die registrierten `InputMaps` intern über mehrere Strukturen.

Das Dictionary `maps` ermöglicht eine direkte Auflösung anhand des Map-Namens.

Die Liste `sortedMaps` enthält eine gecachte, nach Priorität sortierte Verarbeitungsliste.

Der `mapWhitelist` enthält ausschließlich die Map-Namen, die durch den aktuell ausgewählten Input-Context für die Verarbeitung freigegeben wurden.

Damit existieren zwei voneinander getrennte Zustände:

* **Registrierter Zustand:** Welche Maps existieren?
    
* **Aktueller Context-Zustand:** Welche dieser Maps dürfen momentan verarbeitet werden?
    

Die Registry wertet anschließend nur Maps aus, die sowohl registriert als auch in der aktuellen Whitelist enthalten sind.

### ❓ Welche Prozesse führt sie aus?

1. **CreateMap**
    
    * Validiert den Map-Namen.
        
    * Prüft, ob bereits eine Map mit diesem Namen existiert.
        
    * Gibt bei einer vorhandenen Map die bestehende Instanz zurück.
        
    * Erstellt andernfalls eine neue `InputMaps`.
        
    * Vergibt einen monoton steigenden `CreationIndex`.
        
    * Registriert die Map im internen Dictionary.
        
    * Invalidiert den Sortier-Cache.
        
2. **GetMap**
    
    * Validiert den Map-Namen.
        
    * Führt einen Dictionary-Lookup durch.
        
    * Gibt die Map oder `null` zurück.
        
3. **GetAction**
    
    * Validiert Map- und Action-Namen.
        
    * Löst die entsprechende Map auf.
        
    * Löst anschließend die Action innerhalb der Map auf.
        
    * Gibt die `InputAction` oder `null` zurück.
        
4. **SetMapWhitelist**
    
    * Ersetzt die bisherige Map-Whitelist vollständig.
        
    * Validiert jeden übergebenen Map-Namen.
        
    * Stellt sicher, dass jede Map tatsächlich registriert wurde.
        
    * Fügt die gültigen Map-Namen in den aktuellen Whitelist-Zustand ein.
        
5. **Process**
    
    * Validiert den `InputAnalyzer`.
        
    * Baut bei Bedarf den Sortier-Cache neu auf.
        
    * Iteriert über die Maps in deterministischer Prioritätsreihenfolge.
        
    * Überspringt Maps, die nicht in der aktuellen Whitelist enthalten sind.
        
    * Übergibt den aktuellen Input-Zustand an `InputMaps.Evaluate()`.
        
    * Beendet die Verarbeitung, sobald eine Map den Input konsumiert.
        
6. **Clear**
    
    * Zerstört alle registrierten Maps.
        
    * Leert die Map-Verwaltung.
        
    * Leert den Sortier-Cache.
        
    * Leert die aktuelle Context-Whitelist.
        
    * Behält den monotonen `creationCounter`.
        
7. **RebuildSortedMaps**
    
    * Überträgt alle registrierten Maps in den Sortier-Cache.
        
    * Sortiert nach Priorität absteigend.
        
    * Bei gleicher Priorität entscheidet der `CreationIndex`.
        
    * Markiert den Cache anschließend als aktuell.
        
* **Was darf sie nicht tätigen?**
    
    * Sie liest keine Hardware direkt aus.
        
    * Sie registriert keine einzelnen Bindings.
        
    * Sie definiert keine Input-Actions.
        
    * Sie entscheidet nicht selbst, welcher Context ausgewählt wird.
        
    * Sie führt keine Context-Registrierung durch.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**
    
    * Die Registry übernimmt ihre eigenen internen Verwaltungs- und Verarbeitungsaufgaben.
        
    * Die Context-Verwaltung wird über die dafür vorgesehenen Context-Komponenten gesteuert.
        
    * Die eigentliche Action-Map-Evaluation verbleibt bei `InputMaps`.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Registrierung und Speicherung von `InputMaps`.
        
    * Eindeutige Zuordnung von Map-Namen zu Map-Instanzen.
        
    * Auflösung registrierter Maps.
        
    * Auflösung einzelner Actions.
        
    * Deterministische Priorisierung der Maps.
        
    * Verwaltung der aktuellen Map-Whitelist.
        
    * Weiterleitung des aktuellen Input-Zustands an zugelassene Maps.
        
    * Abbruch der Evaluation bei konsumiertem Input.
        
    * Zerstörung und Bereinigung registrierter Maps.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Direkte Hardware-Input-Abfrage.
        
    * Analyse des Hardware-Zustands.
        
    * Definition von Actions.
        
    * Definition einzelner Bindings.
        
    * Auswahl des aktuellen Contexts.
        
    * Speicherung der Context-Definitionen.
        
    * Die interne Evaluation einzelner Maps.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `string name` und `int priority` über `CreateMap()`.
        
    * `string name` über `GetMap()`.
        
    * `string mapName` und `string actionName` über `GetAction()`.
        
    * `IReadOnlyList<string>` über `SetMapWhitelist()`.
        
    * `InputAnalyzer` über `Process()`.
        
* **Output**:
    
    * `IInputMaps` über `CreateMap()`.
        
    * `IInputMaps?` über `GetMap()`.
        
    * `InputAction?` über `GetAction()`.
        
    * Kein Rückgabewert über `SetMapWhitelist()`, `Process()` oder `Clear()`.
        
* **Datenfluss**:
    
    * Action-Maps werden registriert und intern gespeichert.
        
    * Die registrierten Maps werden nach Priorität sortiert.
        
    * Ein Input-Context liefert indirekt die aktuell zugelassenen Map-Namen.
        
    * Diese Map-Namen bilden die Whitelist der Registry.
        
    * Während `Process()` werden nur whitelisted Maps ausgewertet.
        
    * Das Ergebnis von `Evaluate()` entscheidet, ob die weitere Input-Propagation beendet wird.
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Single-Threaded / nicht Thread-Safe**.
    
* Die Registry ist für die Ausführung innerhalb des Engine-Hauptthreads vorgesehen.
    
* Gleichzeitiger Zugriff auf die internen Collections wird nicht unterstützt.
    

### ❓ Hat es besondere Performance Regeln?

* Die Prioritätssortierung wird nicht bei jedem Frame durchgeführt.
    
* `sortedMaps` wird ausschließlich bei `dirty == true` neu aufgebaut.
    
* Map-Auflösung erfolgt über Dictionary-Lookups.
    
* Die Whitelist verwendet ein `HashSet<string>` und ermöglicht dadurch schnelle Membership-Prüfungen während `Process()`.
    
* `Process()` iteriert direkt über den vorbereiteten Sortier-Cache.
    
* `GetAction()` ist als Convenience-Lookup vorgesehen und sollte bei bekannten Action-Referenzen nicht wiederholt im Hot-Path verwendet werden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `InputRegistry` benötigt eine gültige `ILogger`-Instanz.
      
* `Process()` benötigt einen gültigen `InputAnalyzer`.
      
* Maps müssen vor ihrer Verarbeitung registriert worden sein.
      
* Jede Map, die über `SetMapWhitelist()` freigegeben wird, muss bereits registriert sein.
      
* Die Registry muss innerhalb des vorgesehenen Engine-Threads verwendet werden.
      

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Map-Eindeutigkeit**:
    
    * Jeder Map-Name identifiziert innerhalb der Registry höchstens eine `InputActionMaps`-Instanz.
        
* **Prioritätsgarantie**:
    
    * Maps mit höherer Priorität werden vor Maps mit niedrigerer Priorität ausgewertet.
        
* **Determinismus**:
    
    * Bei identischer Priorität wird die Map mit dem niedrigeren `CreationIndex` zuerst ausgewertet.
        
* **Whitelist-Garantie:**
    
    * Eine Map außerhalb der aktuellen Whitelist wird während `Process()` nicht ausgewertet.
        
* **Propagation-Garantie**:
    
    * Sobald eine aktive Map `Evaluate()` mit `true` beantwortet, werden nachfolgende Maps in diesem `Process()`-Aufruf nicht mehr ausgewertet.
        
* **Whitelist-Validität:**
    
    * `SetMapWhitelist()` akzeptiert ausschließlich Namen bereits registrierter Maps.
        
* **Creation-Counter**:
    
    * Der `creationCounter` steigt monoton an und wird auch durch `Clear()` nicht zurückgesetzt.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die `InputRegistry` besitzt keinen eigenen Orchestrator-Lifecycle.

Sie ist Bestandteil des laufenden Input-Cycles und wird während der Runtime über `Process()` verarbeitet.

Der relevante Verarbeitungspfad ist:

1. Context bestimmt zugelassene Maps.
    
2. Whitelist wird an die Registry übertragen.
    
3. `Process()`
    
4. Sortier-Cache prüfen.
    
5. Maps nach Priorität durchlaufen.
    
6. Nicht whitelisted Maps überspringen.
    
7. Zugelassene Map evaluieren.
    
8. Bei `consumed == true` Verarbeitung abbrechen.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Die Registry bildet die interne **Verteiler- und Orchestrierungsschicht zwischen Input-Analyse, Context-Zustand und Action-Map-Evaluation**.

Sie entscheidet nicht, welcher Context aktiv ist, sondern verarbeitet die daraus resultierende Whitelist.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Process()` nicht ausgeführt wird, erhalten die zugelassenen Action-Maps keinen aktuellen Input-Zustand zur Evaluation.

Dadurch können die registrierten Input-Actions innerhalb dieses Frames nicht auf den aktuellen Hardware-Zustand reagieren.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den internen Laufzeit-Datenfluss zwischen Context-Auswahl, Registry und Action-Map-Evaluation.

```mermaid
graph TD
    InputAnalyzer --> InputRegistry
    InputRegistry --> DirtyCheck
    DirtyCheck -->|dirty = true| RebuildSortedMaps
    DirtyCheck -->|dirty = false| SortedMaps
    RebuildSortedMaps --> SortedMaps
    SortedMaps --> EnabledMap
    EnabledMap --> InputActionMaps
    InputActionMaps --> Evaluate
    Evaluate -->|consumed = false| NextMap
    Evaluate -->|consumed = true| StopPropagation
```

Die Context-Komponente bestimmt damit den zulässigen Eingabebereich, während die Registry ausschließlich dessen technische Verarbeitung übernimmt.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    IInputRegistry .-> InputRegistry

    IInputCreateMap .-> InputRegistry
    InputRegistry -->|erstellt| InputMaps

    InputRegistry -->|löst auf| InputAction

    InputContext -->|bestimmt Map-Whitelist| InputRegistry
    InputRegistry -->|setzt| mapWhitelist

    InputAnalyzer -->|liefert Input-Zustand| InputRegistry
    InputRegistry -->|evaluiert| InputMaps
    InputMaps -->|enthält| InputAction
```

* **Classes**:
    
    * `InputRegistry`
        
    * `InputActionMaps`
        
    * `InputAction`
        
    * `InputAnalyzer`
        
* **Interfaces**:
    
    * `IInputRegistry`
        
    * `IInputActionMaps`
        
* **Weitere Dokumentation**:
    
    * `[[InputActions]]`
        
    * `[[InputActionsMaps]]`
        
    * `[[InputAnalyzer]]`
        
    * `[[InputBinding]]`
        
    * `[[InputContext]]`
        
    * `[[InputFacade]]`
        
    * `[[InputManager]]`
        
    * `[[InputState]]`
        
    * `[[InputSubsystem]]`
        

---
