# Todo / Bug / Optimierung Analyse Titel: 'Input Binding System'

---

## Analyse Reihenfolge

### 1. BUGS & Kritische Probleme

| Betroffene Klasse      | Priorität  | Problem                                                   | Grund                                                   |
| ---------------------- | ---------- | --------------------------------------------------------- | ------------------------------------------------------- |
| `KeyCodeBinding`       | 🔴 HOCH    | ~~`IsReleased()` ruft `analyzer.IsPressed()` auf~~            | Release-Events feuern beim Press statt beim Loslassen   |
| `MouseButtonBinding`   | 🔴 HOCH    | ~~`IsReleased()` ruft `analyzer.IsPressed()` auf~~            | Falsche Falling-Edge-Erkennung                          |
| `GamepadButtonBinding` | 🔴 HOCH    | ~~`IsReleased()` ruft `analyzer.IsPressed()` auf~~            | Release-State komplett falsch                           |
| `GamepadAxisBinding`   | 🟡 MITTEL  | ~~`IsPressed()` und `IsHeld()` identisch~~                    | Kein echter Rising-Edge für Achsen                      |
| `GamepadAxisBinding`   | 🟡 MITTEL  | ~~`IsReleased()` wird jedes Frame innerhalb Deadzone `true`~~ | Kein echter Release-Impuls                              |
| Alle ButtonBindings    | 🟡 MITTEL  | ~~`Modifiers` können `null` sein~~                            | Konstruktor validiert Eingabe nicht                     |
| Alle Binding-Klassen   | 🟢 NIEDRIG | ~~Serialisierung nutzt rohe `Enum.ToString()`-Werte~~         | Rename eines Enum-Werts bricht Persistenz               |
| Alle Binding-Klassen   | 🟢 NIEDRIG | ~~Kein Bounds-Check bei Enum-Casts im `InputToken`~~          | Ungültige Werte können undefiniertes Verhalten erzeugen |

---

### 2. 🟤 Performance Probleme / 🔵 Speicher Leaks

| Betroffene Klasse                                                | Priorität  | Problem                                                        | Lösung                                                      |
| ---------------------------------------------------------------- | ---------- | -------------------------------------------------------------- | ----------------------------------------------------------- |
| `KeyCodeBinding` / `MouseButtonBinding` / `GamepadButtonBinding` | 🟡 MITTEL  | ~~`MainToken()` erzeugt bei jedem Call neues Struct~~              | `readonly InputToken mainToken` im Konstruktor vorberechnen |
| Alle ButtonBindings                                              | 🟡 MITTEL  | ~~`Modifiers.All(...)` erzeugt Enumerator pro Query~~              | Klassische `for`-Loop nutzen                                |
| Alle ButtonBindings                                              | 🟡 MITTEL  | ~~`Serialize()` erzeugt jedes Mal neuen String + LINQ Allocation~~ | Cache oder manuelle String-Erzeugung ohne LINQ              |
| `GamepadAxisBinding`                                             | 🟢 NIEDRIG | ~~`MathF.Abs(GetAxis(...))` ruft intern nochmals `GetAxis()`~~     | Wert lokal cachen                                           |
| Alle Binding-Klassen                                             | 🟢 NIEDRIG | ~~`Modifiers.Append(Button)` erzeugt Iterator~~                    | Manuelle String-Building-Logik verwenden                    |

---

### 3. TODOs

| Betroffene Klasse      | Todo                                                         | Aufwand   |
| ---------------------- | ------------------------------------------------------------ | --------- |
| `KeyCodeBinding`       | `IsReleased()` korrekt auf `analyzer.IsReleased()` umstellen | 🟢 Klein  |
| `MouseButtonBinding`   | `IsReleased()` korrekt auf `analyzer.IsReleased()` umstellen | 🟢 Klein  |
| `GamepadButtonBinding` | `IsReleased()` korrekt auf `analyzer.IsReleased()` umstellen | 🟢 Klein  |
| `GamepadAxisBinding`   | Echter Threshold-Crossing-State ergänzen                     | 🟡 Mittel |
| `InputBinding`         | `Deserialize()` / Factory-System ergänzen                    | 🟡 Mittel |
| Alle Binding-Klassen   | Konstruktor-Nullchecks ergänzen                              | 🟢 Klein  |
| `GamepadAxisBinding`   | Deadzone zusätzlich im Konstruktor setzen können             | 🟢 Klein  |
| Alle Binding-Klassen   | Cached `InputToken` statt dynamischer Konstruktion           | 🟢 Klein  |
| Input-System           | Binding-Registry für Runtime-Rebinding ergänzen              | 🟡 Mittel |
| Input-System           | Event-Layer (`OnBindingPressed`) ergänzen                    | 🟡 Mittel |

---

### 4. Optimierungsvorschläge

#### Binding-Token cachen

Aktuell:

* `MainToken()` erzeugt jedes Mal ein neues `InputToken`

Besser:

* `private readonly InputToken mainToken;`
* Im Konstruktor initialisieren
* Spart unnötige Struct-Erzeugungen pro Frame

---

#### LINQ aus Hotpaths entfernen

Aktuell:

* `Modifiers.All(...)`
* `Modifiers.Append(...)`

Problem:

* Zusätzliche Enumerator-/Iterator-Kosten in jedem Input-Query

Besser:

* Klassische `for`-Schleifen
* Besonders wichtig bei tausenden Input-Checks pro Frame

---

#### Axis-State korrekt modellieren

Aktuell:

* `IsPressed()` = `IsHeld()`
* Kein echter Rising-Edge

Besser:

* Vorframe-Achsenwert speichern
* Threshold-Crossing prüfen:

  * vorher `< deadzone`
  * jetzt `>= deadzone`

Dadurch:

* UI-Navigation
* Menüsteuerung
* Trigger-Aktionen
* Controller-Events

werden deterministischer

---

#### Immutable Modifier Collections

Aktuell:

* `GamepadButton[]`
* `KeyCode[]`
* `MouseButton[]`

Problem:

* Array-Referenz kann extern weiter verändert werden

Besser:

* `ReadOnlyMemory<T>`
* oder defensive Array-Kopie im Konstruktor

---

#### Binding Factory statt direkter String-Parser

Aktuell:

* Nur `Serialize()`

Fehlt:

* Zentrale Factory:

  * `"Key:LeftShift+W"`
  * `"Mouse:Left"`
  * `"Axis:LeftStickX"`

Vorteil:

* Savegame-System
* Config-Dateien
* Runtime-Rebinding
* Editor-Integration

---

#### Event-Architektur ergänzen

Aktuell:

* Polling-only Architektur

Empfehlung:

* Optionaler Event-Layer oberhalb des `InputAnalyzer`

Beispiel:

* `OnBindingPressed`
* `OnBindingReleased`

Wichtig:

* Event-System NICHT direkt in `InputBinding`
* Separates `InputActionMap` / `InputDispatcher`

Dadurch:

* UI
* Gameplay
* Console
* Editor

können entkoppelt reagieren

---

#### Manuelles DI sauber halten

Empfohlene Verdrahtung:

```csharp
var inputState = new InputState();
var inputAnalyzer = new InputAnalyzer(inputState, logger);

var moveForward = new KeyCodeBinding(KeyCode.W);
var sprint = new KeyCodeBinding(KeyCode.W, KeyCode.LeftShift);
```

Keine globale Singleton-Registrierung nötig.

---

#### Speicher-/Rendering-/Mesh-Abhängigkeiten

Aktuell positiv:

* Keine Rendering-Abhängigkeit
* Keine GPU-Abhängigkeit
* Keine Mesh-Abhängigkeit
* Keine Dateisystem-Abhängigkeit

Das System ist:

* CPU-lokal
* vollständig gameplay-orientiert
* sauber vom Rendering getrennt

Sehr gute Entkopplung.

---

### 5. Checkliste

#### 🔴 Sofort

* [X] `IsReleased()` in allen drei Button-Bindings fixen
* [ ] LINQ aus Hotpaths entfernen
* [ ] Cached `InputToken` verwenden
* [ ] Null-Sicherheit für Modifier ergänzen

#### 🟡 Später

* [ ] Echter Axis-Rising-Edge
* [ ] Deserialize-/Factory-System ergänzen
* [ ] Optionales Input-Event-System ergänzen
* [ ] Immutable Modifier-Collections einführen

#### 🟢 Nice to have

* [ ] Cached Serialisierung
* [ ] Radiale Deadzone-Unterstützung
* [ ] Runtime-Rebinding-Tools
* [ ] Editor-/Debug-Visualisierung für Bindings

---

## Erstellung / Aktualisierung der Dokumentation

| Version | Datum      | Kurze Beschreibung                        |
| ------- | ---------- | ----------------------------------------- |
| 1.0     | 28-04-2026 | Analyse für Input Binding System erstellt |
