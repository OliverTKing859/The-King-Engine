# Todo / Bug / Optimierung Analyse Titel: `Input Action System`

---

# Analyse Reihenfolge

## 1. BUGS & Kritische Probleme

| Betroffene Klasse | Priorität   | Problem                                                              | Grund                                                                                                           |
| ----------------- | ----------- | -------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------- |
| `InputAction`     | 🟣 KRITISCH | ~~`InputActionType.LongPress` und `DoublePress` werden nie verarbeitet~~ | Enum existiert, aber `EvaluateButton()` behandelt nur `Pressed`, `Held`, `Released` → Actions funktionieren nie |
| `InputAction`     | 🔴 HOCH     | ~~`AxisChanged` nutzt `float.Equals`~~                                   | Float-Vergleich erzeugt potenzielles Event-Flackern durch minimale Analog-Schwankungen                          |
| `InputAction`     | 🔴 HOCH     | ~~`EvaluateAxis()` setzt `IsActive` nie~~                                | Axis-Actions besitzen keinen konsistenten Aktiv-Zustand                                                         |
| `InputAction`     | 🔴 HOCH     | ~~`wasActive` ist für `Pressed`/`Released` logisch problematisch~~       | `binding.IsPressed()` liefert bereits Rising-Edge → zusätzlicher `wasActive`-Filter kann Trigger verschlucken   |
| `InputActionMap`  | 🟡 MITTEL   | ~~`Priority` wird nicht erzwungen~~                                      | Klasse besitzt Priorität, aber keine interne Sortierung/Evaluierungsreihenfolge sichtbar                        |
| `InputActionMap`  | 🟡 MITTEL   | ~~Doppelte Action-Namen nur in `Register()` geprüft~~                    | `Add()` erlaubt weiterhin doppelte Namen                                                                        |
| `InputActionMap`  | 🟡 MITTEL   | ~~`GetAction()` ist O(n)~~                                               | Bei vielen Actions unnötige lineare Suche                                                                       |
| `InputAction`     | 🟡 MITTEL   | ~~`Bindings` öffentlich mutierbar~~                                      | Externer Code kann zur Laufzeit Bindings verändern                                                              |
| `InputAction`     | 🟢 NIEDRIG  | ~~`Triggered` feuert nie dauerhaft bei `Held`~~                          | Event feuert nur Rising-Edge-artig über `wasActive`                                                             |
| `InputAction`     | 🟢 NIEDRIG  | ~~`AxisChanged` feuert nur bei numerischer Änderung~~                    | Kein "Axis stopped" Event oder Threshold-State                                                                  |

---

## 2. 🟤 Performance Probleme / 🔵 Speicher Leaks

| Betroffene Klasse | Priorität  | Problem                                                    | Lösung                                                          |
| ----------------- | ---------- | ---------------------------------------------------------- | --------------------------------------------------------------- |
| `InputActionMap`  | 🔴 HOCH    | ~~`GetAction()` verwendet `FirstOrDefault()`~~                 | `Dictionary<string, InputAction>` parallel verwenden            |
| `InputAction`     | 🔴 HOCH    | ~~`Bindings` als `List<InputBinding>` ohne Capacity~~          | Optional initiale Capacity setzen                               |
| `InputAction`     | 🔴 HOCH    | ~~Axis-Summenbildung iteriert jedes Binding pro Frame~~        | Axis-Bindings getrennt speichern/cachen                         |
| `InputAction`     | 🟡 MITTEL  | ~~`foreach` über polymorphe Bindings erzeugt virtuelle Calls~~ | Hotpath könnte durch spezialisierte Listen optimiert werden     |
| `InputActionMap`  | 🟡 MITTEL  | Logging bei jedem Enable/Disable                           | Spam bei häufigem State-Wechsel                                 |
| `InputAction`     | 🟡 MITTEL  | ~~Events halten starke Referenzen~~                            | Ohne Deregistrierung potenzielle Lifetime-Probleme              |
| `InputAction`     | 🟢 NIEDRIG | ~~`Math.Clamp()` pro Axis-Frame~~                              | Für wenige Inputs irrelevant, bei Tausenden Axis-Inputs messbar |
| `InputActionMap`  | 🟢 NIEDRIG | ~~`actions` nicht readonly exponierbar~~                       | Keine effiziente readonly Iteration möglich                     |

---

## 3. TODOs

| Betroffene Klasse | Todo                                              | Aufwand   |
| ----------------- | ------------------------------------------------- | --------- |
| `InputAction`     | `LongPress` evaluieren                            | 🟡 Mittel |
| `InputAction`     | `DoublePress` evaluieren                          | 🟡 Mittel |
| `InputAction`     | Axis-State (`IsActive`) implementieren            | 🟢 Klein  |
| `InputAction`     | Float-Toleranz für Axis-Vergleich hinzufügen      | 🟢 Klein  |
| `InputActionMap`  | Priority-basierte Sortierung sicherstellen        | 🟢 Klein  |
| `InputActionMap`  | Schnellzugriff via Dictionary ergänzen            | 🟡 Mittel |
| `InputAction`     | Immutable Binding-API einführen                   | 🟡 Mittel |
| `InputAction`     | Optionales `TriggeredEveryFrame` für Held-Actions | 🟢 Klein  |
| `InputAction`     | Event-Unsubscribe-Strategie dokumentieren         | 🟢 Klein  |

---

## 4. Optimierungsvorschläge

### InputAction

* `Bindings` nicht öffentlich mutierbar machen:

  * Statt:

    * `public List<InputBinding> Bindings`
  * Besser:

    * `private readonly List<InputBinding>`
    * `IReadOnlyList<InputBinding>`

---

### InputAction

* Float-Vergleich ersetzen:

  * Statt:

    * `value.Equals(lastAxisValue)`
  * Besser:

    * `MathF.Abs(value - lastAxisValue) > epsilon`

Grund:

* Verhindert Event-Spam durch minimale Stick-Schwankungen.

---

### InputActionMap

* `Dictionary<string, InputAction>` ergänzen.

Grund:

* `GetAction()` wird O(1) statt O(n).

---

### InputAction

* `LongPress` / `DoublePress` nicht im Binding lösen.

Grund:

* Timing gehört architektonisch in `InputAnalyzer` oder dediziertes Timing-System.

---

### InputAction

* Axis-Bindings separat speichern:

  * `List<GamepadAxisBinding>`
  * `List<InputBinding>`

Grund:

* Spart virtuelle Calls im Axis-Hotpath.

---

### InputActionMap

* `actions` als `IReadOnlyList<InputAction>` exponieren.

Grund:

* Gameplay kann lesen ohne Mutation.

---

### InputAction

* Optional EventBus statt direkte Events.

Beispiel Architektur:

* `InputActionTriggeredEvent`
* `InputAxisChangedEvent`

Grund:

* Schwächere Kopplung Gameplay ↔ Input.

---

### DI Architektur Vorschlag

Aktuell:

* `InputActionMap`
  → direkt abhängig von `ILogger`

Sauberer:

* `InputRegistry`
  besitzt Logger
* `InputActionMap`
  bleibt reine Daten-/Evaluierungsklasse

Grund:

* Weniger Core-Abhängigkeiten.

---

### Event Architektur Vorschlag

Aktuell:

* `InputAction` feuert direkte CLR Events.

Problem:

* Harte Referenzen.
* Schwer trackbar.

Alternative:

* Zentrale `InputEventDispatcher`

Beispiel:

* `PlayerJumpAction`
* `InventoryOpenAction`
* `CameraZoomAxisChanged`

Dadurch:

* Gameplay entkoppelt vom Input-System.
* Replay/Recording später einfacher.

---

### Speicher / Rendering / Mesh Kopplung

In diesem Subsystem aktuell:

| Bereich   | Kopplung vorhanden? | Beschreibung                                |
| --------- | ------------------- | ------------------------------------------- |
| Rendering | ❌ Nein              | Keine GL-/GPU-Abhängigkeit                  |
| Mesh      | ❌ Nein              | Kein Mesh-Zugriff                           |
| Speicher  | 🟡 Leicht           | Events können Objekt-Lifetimes verlängern   |
| Gameplay  | 🟡 Mittel           | Actions direkt an Gameplay-Events gekoppelt |

---

### Architektur Verbesserung

Empfohlene Pipeline:

```text
Raw Input Devices
    ↓
InputAnalyzer
    ↓
InputActionMap
    ↓
InputEventDispatcher
    ↓
Gameplay Systems
```

Dadurch:

* Input bleibt vollständig renderer-unabhängig.
* Replay/Input-Recording später möglich.
* Multiplayer-Input leichter synchronisierbar.
* Hot-Reload von ActionMaps einfacher.

---

## 5. Checkliste

### 🔴 Sofort

* [X] `LongPress` implementieren oder Enum entfernen
* [X] `DoublePress` implementieren oder Enum entfernen
* [X] Float-Vergleich in `AxisChanged` ersetzen
* [X] `GetAction()` auf Dictionary umstellen
* [X] `Bindings` nicht öffentlich mutierbar lassen

---

### 🟡 Später

* [X] Axis-State (`IsActive`) korrekt setzen
* [ ] Priority-Sortierung absichern
* [ ] EventBus/EventDispatcher evaluieren
* [ ] Axis-Bindings separat optimieren
* [ ] Logging reduzieren

---

### 🟢 Nice to have

* [ ] Readonly Collections exponieren
* [X] Held-Event-Modi erweitern
* [ ] Input Recording vorbereiten
* [ ] Replay-fähige Action-Events vorbereiten
* [ ] Deterministische Input-Snapshots evaluieren

---

## Erstellung / Aktualisierung der Dokumentation

| Version | Datum      | Kurze Beschreibung                                                        |
| ------- | ---------- | ------------------------------------------------------------------------- |
| 1.0     | 28-04-2026 | Analyse für `InputAction`, `InputActionMap` und `InputActionType` ergänzt |
