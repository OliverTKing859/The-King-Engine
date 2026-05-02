# Todo / Bug / Optimierung Analyse Titel: `InputAnalyzer / InputChord / InputToken`

---

## Analyse Reihenfolge

### 1. BUGS & Kritische Probleme

| Betroffene Klasse | Priorität  | Problem                                                                      | Grund                                                                |
| ----------------- | ---------- | ---------------------------------------------------------------------------- | -------------------------------------------------------------------- |
| `InputAnalyzer`   | 🔴 HOCH    | ~~`currentTime` in `Update(float delta, float currentTime)` wird nie verwendet~~ | API suggeriert Zeitabhängigkeit, erzeugt unnötige Parameterkopplung  |
| `InputAnalyzer`   | 🔴 HOCH    | ~~Enum-Casts aus `InputToken.Code` ohne Validierung~~                            | `(KeyCode)token.Code` etc. können ungültige Enum-Werte erzeugen      |
| `InputAnalyzer`   | 🟡 MITTEL  | ~~`IsDoublePressed` akzeptiert identische `elapsed`-Werte                      | Bei Fixed-Timestep oder falscher Zeitquelle mögliches False-Positive |
| `InputAnalyzer`   | 🟡 MITTEL  | ~~`UpdateHold` nutzt LINQ + `ToList()` pro Frame~~                               | Zusätzliche Allocations im Hotpath                                   |
| `InputAnalyzer`   | 🟡 MITTEL  | ~~Modifier-Reihenfolge wird nicht validiert~~                                    | Combo feuert unabhängig von Eingabereihenfolge                       |
| `InputAnalyzer`   | 🟢 NIEDRIG | `logger` Feld wird nur im Konstruktor genutzt                                | Dauerhafte Referenz ohne weiteren Nutzen                             |
| `InputChord`      | 🟢 NIEDRIG | ~~`Modifiers` speichert Array direkt als `IReadOnlyList`~~                       | Keine echte Immutable-Garantie bei extern weiterverwendetem Array    |

---

### 2. 🟤 Performance Probleme / 🔵 Speicher Leaks

| Betroffene Klasse | Priorität  | Problem                                                      | Lösung                                                |
| ----------------- | ---------- | ------------------------------------------------------------ | ----------------------------------------------------- |
| `InputAnalyzer`   | 🔴 HOCH    | ~~`UpdateHold` erzeugt LINQ-Enumeratoren + temporäre `List<T>`~~ | LINQ entfernen, manuelle Schleifen verwenden          |
| `InputAnalyzer`   | 🔴 HOCH    | ~~Mehrfaches `HashSet.Contains()` pro Query~~                    | Ergebnis lokal cachen oder Query-Pfade zentralisieren |
| `InputAnalyzer`   | 🟡 MITTEL  | ~~Jede Combo-Abfrage erzeugt neue `InputChord` + Arrays~~        | Statische gecachte Chords oder direkte Checks         |
| `InputAnalyzer`   | 🟡 MITTEL  | ~~`Modifiers.Select(...).ToArray()` erzeugt Allocations~~        | `Span<InputToken>` oder gecachte Modifier verwenden   |
| `InputAnalyzer`   | 🟡 MITTEL  | ~~Hold-Dictionaries wachsen dynamisch~~                          | Optional Initial-Capacity setzen                      |
| `InputAnalyzer`   | 🟢 NIEDRIG | ~~`GetValueOrDefault` mehrfach im Hotpath~~                      | `TryGetValue` lokal minimal effizienter               |
| `InputAnalyzer`   | 🟢 NIEDRIG | ~~Drei getrennte Hold-Dictionaries~~                             | Gemeinsames generisches Hold-System möglich           |

---

### 3. TODOs

| Betroffene Klasse | Todo                                           | Aufwand   |
| ----------------- | ---------------------------------------------- | --------- |
| `InputAnalyzer`   | Radiale Deadzone statt axisbasierter Deadzone  | 🟡 Mittel |
| `InputAnalyzer`   | Repeat-Key-System (`IsRepeating`) ergänzen     | 🟡 Mittel |
| `InputAnalyzer`   | Sichere Enum-Validierung für `InputToken.Code` | 🟢 Klein  |
| `InputAnalyzer`   | Mixed-Device-Chords testen und dokumentieren   | 🟢 Klein  |
| `InputAnalyzer`   | `currentTime` entfernen oder aktiv verwenden   | 🟢 Klein  |
| `InputChord`      | Immutable-Schutz für Modifier-Daten            | 🟢 Klein  |

---

### 4. Optimierungsvorschläge

#### `UpdateHold()` ohne LINQ/Allocations

Aktuell:

* `.Where(...).ToList()`
* Iterator + Heap-Allocation pro Frame

Besser:

* Temporären Removal-Buffer verwenden
* Oder `CollectionsMarshal` + manuelle Iteration

Beispiel:

```csharp
private static readonly List<T> removeBuffer = [];

foreach (var key in hold.Keys)
{
    if (!current.Contains(key))
        removeBuffer.Add(key);
}

foreach (var key in removeBuffer)
    hold.Remove(key);

removeBuffer.Clear();
```

---

#### Radiale Deadzone für Analogsticks

Aktuell:

* Quadratische Deadzone
* Diagonale Inputs verhalten sich inkonsistent

Besser:

* Stick-Vektor-Länge prüfen

Beispiel:

```csharp
var stick = new Vec2D<float>(x, y);

if (stick.Length < deadzone)
    return Vec2D<float>.Zero;
```

---

#### Combo-Allocations eliminieren

Methoden wie:

* `IsKeyComboPressed`
* `IsMouseComboPressed`
* `IsGamepadComboPressed`

erzeugen jedes Mal:

* neues `InputChord`
* neues Array
* LINQ-Allocation

Besser:

* Vorregistrierte Chords
* Oder direkte Modifier-Schleife

---

#### Generische Button-State-Abstraktion

Aktuell:

* Keyboard / Mouse / Gamepad duplizieren große Teile der Logik

Möglich:

* Internes generisches Utility-System

Beispiel:

```csharp
private static bool IsPressed<T>(
    HashSet<T> current,
    HashSet<T> previous,
    T value)
    where T : notnull
```

Reduziert:

* Copy-Paste
* Wartungskosten
* Bug-Duplikation

---

#### `InputToken` absichern

Aktuell:

```csharp
(KeyCode)token.Code
```

Besser:

```csharp
Enum.IsDefined(typeof(KeyCode), token.Code)
```

Oder:

* Eigene `TryConvert`
* Debug-Assertions
* Validierung beim Erstellen von `InputToken`

---

#### Manuelles DI verbessern

Aktuell:

* `InputAnalyzer` hängt direkt an `InputState`

Gut:

* Sehr geringe Kopplung
* Keine Rendering-/GPU-Abhängigkeiten

Verbesserung:

* `IInputStateSnapshot`
* Readonly-Abstraktion

Beispiel:

```csharp
var analyzer = new InputAnalyzer(inputStateSnapshot, logger);
```

Dadurch:

* Tests einfacher
* Replay-System möglich
* Input-Aufzeichnung möglich

---

#### Event-System ergänzen

Aktuell:

* Polling-only-System

Optional ergänzbar:

* `OnKeyPressed`
* `OnComboTriggered`
* `OnLongPress`

Architektur:

```csharp
InputManager
 └─ aktualisiert InputState
 └─ ruft InputAnalyzer.Update()
 └─ feuert Events
```

Vorteil:

* UI-Systeme
* Editor
* Console
* Debug-Overlay

müssen nicht permanent pollen.

---

#### Speicher / Rendering / Mesh Entkopplung

| Bereich                | Zustand              |
| ---------------------- | -------------------- |
| Rendering-Abhängigkeit | ✅ Keine              |
| GPU-Abhängigkeit       | ✅ Keine              |
| Mesh-Abhängigkeit      | ✅ Keine              |
| Speicherkopplung       | 🟢 Sehr gering       |
| ECS-Kompatibilität     | ✅ Hoch               |
| Async-Kompatibilität   | 🟡 Nur lesend sicher |
| Thread-Sicherheit      | 🔴 Nicht thread-safe |

---

#### Threading-Hinweis

`InputState` wird direkt gelesen:

* Kein Locking
* Keine Snapshot-Kopie

Falls später:

* Input-Thread
* Network-Replay
* Async-Editor

hinzukommt:
→ Snapshot-System oder Double-Buffering nötig.

---

### 5. Checkliste

#### 🔴 Sofort

* [X] LINQ + `ToList()` aus `UpdateHold()` entfernen
* [X] Enum-Casts absichern
* [X] Combo-Allocations reduzieren
* [X] `currentTime` entweder entfernen oder verwenden

#### 🟡 Später

* [X] Radiale Deadzone implementieren
* [ ] Gemeinsame generische State-Utilities bauen
* [ ] Repeat-Key-System ergänzen
* [ ] Snapshot-/Readonly-Abstraktion für `InputState`

#### 🟢 Nice to have

* [ ] Event-System ergänzen
* [ ] Mixed-Device-Chords testen (teilweise fertig)
* [ ] Hold-Dictionary-Capacities vorkonfigurieren
* [X] Immutable-Modifier-Schutz verbessern
* [ ] Enum Iteration Optimierung

---

## Erstellung / Aktualisierung der Dokumentation

| Version | Datum      | Kurze Beschreibung                                                  |
| ------- | ---------- | ------------------------------------------------------------------- |
| 1.0     | 28-04-2026 | Analyse für `InputAnalyzer`, `InputChord` und `InputToken` erstellt |