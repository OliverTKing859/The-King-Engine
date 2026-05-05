# Todo / Bug / Optimierung Analyse Titel: `InputRegistry`

---

## Analyse Reihenfolge

### 1. BUGS & Kritische Probleme

| Betroffene Klasse | Priorität  | Problem                                                           | Grund                                                                             |
| ----------------- | ---------- | ----------------------------------------------------------------- | --------------------------------------------------------------------------------- |
| `InputRegistry`   | 🔴 HOCH    | ~~`Process()` nutzt LINQ im Frame-Critical-Path~~                     | `Where()` + `OrderByDescending()` erzeugen Enumerator-/Sortier-Overhead pro Frame |
| `InputRegistry`   | 🔴 HOCH    | ~~Prioritätsreihenfolge bei gleicher Priority nicht deterministisch~~ | `Dictionary.Values` garantiert keine stabile Reihenfolge                          |
| `InputRegistry`   | 🟡 MITTEL  | ~~`GetAction()` Verhalten bei doppelten Action-Namen undefiniert~~    | Erste gefundene Action hängt von Dictionary-Iteration ab                          |
| `InputRegistry`   | 🟡 MITTEL  | ~~`RegisterEngineDefault()` kann mehrfach aufgerufen werden~~         | Duplicate-Warnings + potenziell unerwartete Bindings                              |
| `InputRegistry`   | 🟡 MITTEL  | ~~`Clear()` invalidiert externe Action-Referenzen~~                   | Systeme können weiterhin Referenzen auf entfernte Actions halten                  |
| `InputRegistry`   | 🟢 NIEDRIG | ~~Keine Validierung für leere oder whitespace Map-Namen~~             | Kann Debugging und Logging erschweren                                             |

---

### 2. 🟤 Performance Probleme / 🔵 Speicher Leaks

| Betroffene Klasse           | Priorität  | Problem                                                  | Lösung                                                   |
| --------------------------- | ---------- | -------------------------------------------------------- | -------------------------------------------------------- |
| `InputRegistry.Process()`   | 🔴 HOCH    | ~~LINQ + Runtime-Sortierung pro Frame~~                      | Sortierte Liste bei `CreateMap()` pflegen                |
| `InputRegistry.Process()`   | 🔴 HOCH    | ~~`OrderByDescending()` allokiert intern Sortierstrukturen~~ | Pre-Sorted `List<InputActionMap>` verwenden              |
| `InputRegistry.GetAction()` | 🟡 MITTEL  | ~~Globale Action-Suche ist O(Maps × Actions)~~               | Optionales Action-Lookup-Dictionary pflegen              |
| `InputRegistry.Clear()`     | 🟡 MITTEL  | ~~Event-Subscriber bleiben potenziell extern referenziert~~  | Maps/Actions aktiv entkoppeln oder Dispose-Pfad ergänzen |
| `InputRegistry`             | 🟢 NIEDRIG | ~~Sehr viele Logger-Aufrufe bei Runtime-State-Wechseln~~     | Optional Debug-Level oder Conditional Logging            |

---

### 3. TODOs

| Betroffene Klasse | Todo                                       | Aufwand   |
| ----------------- | ------------------------------------------ | --------- |
| `InputRegistry`   | Allocationsfreie `Process()`-Pipeline      | 🟡 Mittel |
| `InputRegistry`   | Deterministische Prioritätsverarbeitung    | 🟢 Klein  |
| `InputRegistry`   | Runtime-Rebinding-System                   | 🔴 Groß   |
| `InputRegistry`   | Input-Profil-Persistenz                    | 🔴 Groß   |
| `InputRegistry`   | Action-Consumption-System (UI vs Gameplay) | 🔴 Groß   |
| `InputRegistry`   | Layer-/Context-Stack-System                | 🔴 Groß   |
| `InputRegistry`   | Action-Lookup-Cache                        | 🟡 Mittel |
| `InputRegistry`   | Thread-Safety-Konzept evaluieren           | 🟡 Mittel |
| `InputRegistry`   | Hot-Reload für Input-Konfigurationen       | 🟡 Mittel |

---

### 4. Optimierungsvorschläge

#### `Process()` allocationsfrei machen

Aktuell:

* `maps.Values.Where(...).OrderByDescending(...)`

Problem:

* Enumerator-Ketten
* Sortier-Allocation
* CPU-Overhead pro Frame

Besser:

* Separate `List<InputActionMap> sortedMaps`
* Nur bei `CreateMap()` sortieren
* `for`-Loop statt LINQ

---

#### Deterministische Reihenfolge absichern

Zusätzlich zur Priority:

* sekundäre Sortierung nach Registrierungsreihenfolge
* oder monotonic `CreationIndex`

Sonst:

* Multiplayer-Replays
* deterministische Inputs
* Tool-Assisted-Replays

werden inkonsistent.

---

#### `GetAction()` Cache ergänzen

Aktuell:

* O(n)-Traversal aller Maps

Besser:

* `Dictionary<string, InputAction> globalActions`

Vorteile:

* O(1)-Lookup
* weniger Traversal im Gameplay-Code

---

#### `RegisterEngineDefault()` absichern

Aktuell mehrfach aufrufbar.

Besser:

* internes Flag:

  * `defaultsRegistered`

Verhindert:

* doppelte Registrierungen
* Warning-Spam
* inkonsistente Bindings

---

#### Event-Entkopplung verbessern

Aktuell:

* `InputAction` Events direkt gebunden

Problem:

* starke Objektkopplung

Besser:

* zentrale EventQueue:

  * `InputActionTriggeredEvent`
  * `InputAxisChangedEvent`

Vorteile:

* bessere Gameplay-Entkopplung
* Replay-Systeme einfacher
* Netzwerk-Synchronisierung einfacher
* Async Recording möglich

---

#### Explizites DI verbessern

Aktuelle Abhängigkeiten:

| Klasse           | Abhängigkeit     |
| ---------------- | ---------------- |
| `InputRegistry`  | `ILogger`        |
| `InputRegistry`  | `InputActionMap` |
| `InputActionMap` | `InputAction`    |
| `InputAction`    | `InputBinding`   |

Sauber:

```csharp
var inputRegistry = new InputRegistry(logger);
inputRegistry.RegisterEngineDefault();
```

Keine versteckten Singleton-Abhängigkeiten sichtbar → gut.

---

#### Speicher-/Rendering-/Mesh-Abhängigkeiten

Im bereitgestellten Code:

| Bereich       | Abhängigkeit vorhanden? | Bemerkung                  |
| ------------- | ----------------------- | -------------------------- |
| Rendering     | ❌ Nein                  | Sehr gut entkoppelt        |
| Mesh-System   | ❌ Nein                  | Keine GPU-/Mesh-Kopplung   |
| Speicher/GPU  | ❌ Nein                  | Kein VRAM-/Native-Handling |
| Async-Systeme | ❌ Nein                  | Keine Task-/Job-Kopplung   |

Das System ist aktuell sauber CPU-seitig isoliert.

---

#### `InputActionMap` Snapshot-System vorbereiten

Für zukünftige Async-/Multiplayer-Systeme sinnvoll:

* immutable Frame-Snapshot
* InputFrame struct
* deterministic playback

Würde später helfen bei:

* Replay
* Networking
* Prediction
* Rollback

---

#### `InputActionType` teilweise unimplementiert

Enums vorhanden:

* `LongPress`
* `DoublePress`

Aber:

* keine Evaluation vorhanden

Aktuell stillschweigend unsupported.

Besser:

* explizite Exception
* oder Warning beim Registrieren

---

#### Beispiel-Fix für `Process()`

```csharp
for (int i = 0; i < sortedMaps.Count; i++)
{
    var map = sortedMaps[i];

    if (!map.Enabled)
        continue;

    map.Evaluate(analyzer);
}
```

---

### 5. Checkliste

#### 🔴 Sofort

* [X] LINQ aus `Process()` entfernen
* [ ] Deterministische Prioritätsreihenfolge absichern
* [ ] `LongPress` / `DoublePress` entweder implementieren oder blockieren
* [ ] `RegisterEngineDefault()` gegen Mehrfachregistrierung absichern

#### 🟡 Später

* [ ] Globalen Action-Lookup-Cache ergänzen
* [ ] EventQueue-System statt direkter Events evaluieren
* [ ] Replay-/Snapshot-System vorbereiten
* [ ] Thread-Safety-Konzept definieren

#### 🟢 Nice to have

* [ ] Hot-Reload für Input-Configs
* [ ] Persistente Input-Profile
* [ ] Input-Layer-System
* [ ] Action-Consumption-System

---

## Erstellung / Aktualisierung der Dokumentation

| Version | Datum      | Kurze Beschreibung                      |
| ------- | ---------- | --------------------------------------- |
| 1.0     | 28-04-2026 | Analyse für `InputRegistry` hinzugefügt |
