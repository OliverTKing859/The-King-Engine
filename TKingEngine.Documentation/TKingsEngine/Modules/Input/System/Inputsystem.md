Hier ist die zusammengeführte Dokumentation deines Input-Systems, strukturiert nach deinem gewünschten Template und basierend auf den bereitgestellten Inhalten der einzelnen Subsysteme.

***

# Dokumentation Titel: 'Input System'

## Kurzbeschreibung
Das Input System ist ein mehrschichtiges Framework zur Orchestrierung der gesamten Eingabeverarbeitung innerhalb der Engine. Es abstrahiert plattformspezifische Hardware-Rohdaten (Silk.NET) in einen engine-internen Zustand und bietet über Analyzer und Bindings eine entkoppelte, action-basierte Schnittstelle. Die zentrale Steuerung erfolgt durch den `InputManager`, der den Frame-Lebenszyklus und die Priorisierung logischer Eingabemaps verwaltet.

---

## Zweck
Das Ziel des Systems ist die vollständige Entkopplung von Hardware-Details und Gameplay-Logik. Es existiert, um eine frame-synchrone, deterministische Datenpipeline bereitzustellen, die komplexe Eingabemuster (wie Double-Press oder Kombos) erkennt und mehrere Eingabegeräte (Tastatur, Maus, Gamepad) unter einer einheitlichen Action-Abstraktion zusammenführt.

---

## Verantwortlichkeiten

### Der Input Manager (Orchestrator)
* Koordination des gesamten Engine-Lifecycles (`Initialize`, `PreTick`, `PostTick`).
* Verwaltung der registrierten Eingabegeräte und des globalen `InputState`.
* Synchronisierung der Datenpipeline und Aktualisierung des `InputAnalyzer`.
* Bereitstellung der zentralen Gameplay-Fassade (`IInput`).

### Das Subsystem (Core-Komponenten)
* **Input Devices:** Übersetzung von Silk.NET-Events in engine-interne Events; Delta-Berechnung für die Maus.
* **Input State:** Frame-basierte Speicherung von Snapshots (Current/Previous) zur Flankenerkennung.
* **Input Analyzer:** Interpretation von Rohdaten in semantische Queries (Hold-Zeiten, Double-Press, Chords).
* **Input Registry:** Verwaltung von `InputActionMap`s und deren Prioritätsauswertung.
* **Input Binding:** Kapselung spezifischer Tasten- oder Achsenbelegungen inkl. Serialisierung.

### Nicht-Verantwortlichkeiten
* Kein direktes Polling von Hardware innerhalb der Gameplay-Systeme.
* Kein Support für Hot-Plug (Geräteerkennung nur bei Start).
* Keine Verwaltung mehrerer Geräte desselben Typs (nur Index `[0]`).
* Kein Rumble oder Force-Feedback.
* Keine automatische Persistenz (Speichern/Laden von Configs muss extern erfolgen).

---

## Architektur
Das System folgt einem geschichteten Datenfluss-Modell:
1.  **Geräteebene:** Physische Hardware wird über Silk.NET abstrahiert.
2.  **State-Ebene:** Rohdaten werden in den `InputState` (Snapshots) überführt.
3.  **Analyse-Ebene:** Der `InputAnalyzer` berechnet Zeit- und Kombinations-Logik.
4.  **Binding-Ebene:** Abstraktion einzelner Tasten zu `InputBindings`.
5.  **Action-Ebene:** Logische Gruppierung in `InputActionMaps` innerhalb der `InputRegistry`.
6.  **Fassade:** Der `InputManager` liefert die finalen `IsActionPressed`-Antworten an das Gameplay.

---

## Datenstrukturen

```csharp
// Zentraler Snapshot des Eingabezustands
public class InputState
{
    public HashSet<KeyCode> CurrentKeys;
    public HashSet<KeyCode> PreviousKeys;
    public Vector2 MousePosition;
    public Vector2 MouseDelta;
    public Dictionary<GamepadAxis, float> Axes;
}

// Repräsentation einer Eingabekombination
public struct InputChord
{
    public InputToken Main;
    public InputToken[] Modifiers;
}

// Eine logische Action-Map für Priorisierung
public class InputActionMap
{
    public string Name;
    public int Priority;
    private Dictionary<string, InputAction> _actions;
}
```

---

## Pipeline des Systems

### Pipeline
```mermaid
graph TB

	OS{OS} --Silk.NET--> De[Devices]
    
    subgraph DE[Devices]
    De --Silk.NET.Input--> DK([Keyboard])       --KeyConverter     -->IS[Input State]
    De --Silk.NET.Input--> DM([Mouse])          --MouseConverter   -->IS
    De --Silk.NET.Input--> DG([Gamepad])        --GamepadConverter -->IS
    De --Silk.NET.Input--> DAG([Gamepad Axis])  --GamepadConverter -->IS
    end

    DE --> IAN(Input Analyzer) --> BD

    subgraph BD[Bindings]
        KB(Key Binding)           --> IB(Input Binding)
        MB(Mouse Binding)         --> IB
        GB(Gamepad Binding)       --> IB
        GAB(Gamepad Axis Binding) --> IB
    end
    
    BD --> IA(Input Action)
    IA --> IAM(Input Action Maps)
    IAM --> IR(Input Registry)
    IR --> IM(Input Manager)
```

### Pipeline Beschreibung
1.  **Erfassung:** Silk.NET registriert OS-Events (Key Down, Mouse Move).
2.  **Konvertierung:** Converter mappen Silk.NET-Enums auf engine-interne Enums.
3.  **State-Update:** `InputState.BeginFrame` schiebt den aktuellen Zustand in den "Previous"-Buffer.
4.  **Analyse:** Der `InputAnalyzer` berechnet Deltas, Hold-Zeiten und prüft auf Double-Presses.
5.  **Evaluation:** Die `InputRegistry` iteriert über alle Maps (nach Priorität) und evaluiert die Bindings gegen den Analyzer.
6.  **Output:** Gameplay-Systeme erhalten boolesche oder fließkomma-basierte Werte über den `InputManager`.

---

## Inputs / Outputs

### Inputs
* Rohe OS-Events via Silk.NET (KeyboardState, MouseState, GamepadState).
* Konfigurationsdaten für Bindings (Strings für Serialisierung).
* `deltaTime` und `currentTime` für zeitbasierte Analysen.

### Outputs
* `IsActionPressed` / `IsActionReleased` (bool).
* `GetActionAxis` (float).
* Maus-Deltas und Scroll-Informationen (Vector2).
* Serialisierte Binding-Strings (z.B. `Key:W+LShift`).

---

## Abhängigkeiten
* **Silk.NET.Input:** Basis für die Hardware-Kommunikation.
* **Engine Lifecycle:** Integration in die PreTick/PostTick-Phasen.
* **Logging-System:** Zur Meldung fehlender Geräte oder falscher Mappings.

---

## State / Determinismus
* **Frame-Abhängigkeit:** Das System ist stark frame-abhängig, da es auf Snapshots basiert.
* **Determinismus:** Die Logik selbst ist deterministisch, hängt jedoch von den OS-Zeitstempeln und der Frame-Rate ab (insbesondere bei Double-Press-Erkennung).
* **Random:** Es wird kein Zufall verwendet.

---

## Constraints
* **Performance:** Die globale Action-Suche in der Registry ist $O(n)$.
* **Memory:** Die Registry hält Maps persistent; aktuell kein automatisches Entladen.
* **Threading:** Das System ist primär für den Main-Thread ausgelegt; `InputState` ist nicht thread-safe.
* **Geräte-Limit:** Maximal ein Gerät pro Typ (Index 0).

---

## Fehlerfälle / Edge Cases
* **Mehrere Maps mit gleicher Action:** Die erste gefundene Action (abhängig von Dictionary-Iteration) wird zurückgegeben.
* **Cursor-Modus-Wechsel:** Beim Sperren/Verstecken des Cursors wird das nächste Mouse-Delta ignoriert (`skipNextDelta`), um "Spikes" zu verhindern.
* **Unbekannte Keys:** Silk.NET-Keys ohne Mapping werden geloggt und verworfen.
* **Fehlende `BeginFrame`-Aufrufe:** Führen zum Versagen der `JustPressed`-Logik, da Current und Previous State identisch bleiben.

---

## Erweiterbarkeit
* Neue Eingabegeräte können durch Implementierung von `IInputDevice` hinzugefügt werden.
* Neue Binding-Typen (z.B. für VR-Controller) können von `InputBinding` erben.
* Das System unterstützt bereits die Serialisierung, was die Implementierung eines UI-basierten Rebinding-Menüs ermöglicht.

---

## Coding Konventionen
* **Immutable Bindings:** Bindings sollten nach der Konstruktion nicht verändert werden.
* **Naming:** Actions folgen dem PascalCase (z.B. `MoveForward`).
* **Safety:** Direkte Index-Zugriffe auf Dictionaries im `InputState` vermeiden; stattdessen `TryGetValue` oder Query-Layer nutzen.

---

## Offene Punkte / TODOs
* **Funktionaler Bug:** `IsReleased` in den Button-Bindings nutzt fälschlicherweise `IsPressed` (Logik-Fehler).
* **Featurerequest:** Radiale Deadzone für Gamepad-Sticks (aktuell nur quadratisch pro Achse).
* **Architektur:** `GamepadAxisConverter` und `TriggerValues`-Dictionary im `InputState` sind aktuell toter Code/redundant.
* **Performance:** LINQ-Abfragen in der `InputRegistry` durch allocationsfreie Iterationen ersetzen.
* **Support:** Hot-Plugging und Multi-Device-Support implementieren.

---

## Lange Beschreibung
Das System fungiert als zentrales Nervensystem für Benutzereingaben. Es beginnt bei der `SilkNetInputFactory`, die physische Geräte instanziiert. Diese Geräte "füttern" den `InputState` mit Rohdaten. Der Clou liegt in der Trennung von **"Was wurde gedrückt?"** (Analyzer) und **"Was bedeutet das?"** (Registry/Actions). 
Ein Gameplay-Programmierer fragt niemals: "Ist die Leertaste gedrückt?", sondern: "Wurde die Action 'Jump' ausgelöst?". Der `InputManager` prüft daraufhin in der `InputRegistry`, welche `InputActionMap` gerade aktiv ist (z.B. 'UI' vor 'Gameplay') und ob die dort hinterlegten `InputBindings` (z.B. `Key.Space` oder `Gamepad.ButtonA`) die Bedingung erfüllen. Dies erlaubt einen nahtlosen Wechsel zwischen Steuerungsarten und eine einfache Priorisierung von Menüs gegenüber dem Spielgeschehen.

---

## Erstellung / Aktualisierung der Dokumentation
| Version | Datum | Kurze Beschreibung |
|---|---|---|
| 1.0 | 28-04-2026 | Zusammenführung der Subsystem-Dokumentationen (Manager, State, Analyzer, Binding, Registry, Device) |