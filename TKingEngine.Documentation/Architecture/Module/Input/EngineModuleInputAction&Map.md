# 🎮 Input Action & Map Subsystem Dokumentation

## 🧩 Subsystem Class Overview

* `InputActionType` — Enum
* `IInputAction` — Interface
* `IInputActionMap` — Interface
* `InputAction` — Implementierung
* `InputActionMap` — Implementierung

---

## 🧠 Summary

Das Input Action Subsystem bildet eine **semantische Abstraktionsschicht** über rohe Eingabedaten.

Es entkoppelt Gameplay-Systeme vollständig von Hardware-Polling, indem es Eingaben in **benannte, typisierte Aktionen** gruppiert, die in priorisierten Maps organisiert sind.

👉 Problem, das gelöst wird:
Gameplay-Code soll niemals direkt Keyboard, Mouse oder Gamepad abfragen müssen, sondern nur logische Aktionen wie *„Jump“*, *„Attack“* oder *„Interact“* verwenden.

---

## 🎯 Responsibilities

* Registrierung benannter Input-Actions mit Verhaltenstypen:
  `Pressed`, `Held`, `Released`, `LongPress`, `DoublePress`, `Axis`
* Aggregation mehrerer Geräte-Bindings (Keyboard / Mouse / Gamepad) in einer Action
* Evaluation pro Frame:

  * aktive Zustände
  * Edge-Transitions (`JustPressed`, `JustReleased`)
  * Axis-Änderungen
* Event-Auslösung:

  * `Triggered`
  * `AxisChanged`
  * `AxisStarted`
  * `AxisStopped`
* Gruppierung in **InputActionMaps** mit Priorität
* Aktivieren/Deaktivieren kompletter Maps
* Consumption-System (verhindert doppelte Verarbeitung pro Frame)
* **Zero-Allocation Evaluation im Hot Path**

---

### 🚫 Nicht-Verantwortlichkeiten

* Kein direktes Polling von Device-State → übernimmt `InputAnalyzer`
* Keine Definition von Bindings (nur Verwendung / Speicherung)
* Kein Routing über EventBus (direkte C# Events statt Engine-Bus)
* Keine Ownership von Input Devices oder Silk.NET Kontext
* Kein Rebinding / Persistenzsystem
* Keine Kontrolle über Input Pipeline Reihenfolge (das macht `InputRegistry`)

---

## 📥📤 Inputs / Outputs

### 📥 Inputs

| Quelle                                                   | Beschreibung                                  |
| -------------------------------------------------------- | --------------------------------------------- |
| `InputAnalyzer`                                          | Frame-genaue Input-State-Auswertung           |
| `InputActionType`                                        | Definiert das Evaluationsverhalten der Action |
| `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` | Bindings pro Action                           |
| `Enable()` / `Disable()`                                 | Lifecycle-Steuerung der Maps                  |

---

### 📤 Outputs

| Output                                              | Beschreibung                               |
| --------------------------------------------------- | ------------------------------------------ |
| `IsActive`, `JustPressed`, `JustReleased`, `IsHeld` | Digitale Zustände                          |
| `IsDoublePressed`, `IsLongPressed`                  | Zeitbasierte Zustände                      |
| `lastAxisValue`                                     | Letzter Analogwert                         |
| `Triggered`                                         | Event bei Aktivierung/Deaktivierung        |
| `AxisStarted`                                       | Axis geht von 0 → aktiv                    |
| `AxisStopped`                                       | Axis geht von aktiv → 0                    |
| `AxisChanged`                                       | Änderung über `AxisChangeEpsilon (0.001f)` |
| `Consumed`                                          | Blockiert niedrigere Prioritäts-Maps       |

---

## ⚙️ Pipeline

Ausgeführt pro Frame durch `InputRegistry`:

### 1️⃣ Map-Level Verarbeitung

* Maps werden nach `Priority` sortiert
* Tie-Breaker: `CreationIndex`
* Überspringen wenn:

  * `IsDestroyed == true`
  * `Enabled == false`

---

### 2️⃣ Action-Level Verarbeitung

Für jede Action in der Map:

1. `Evaluate(analyzer)` aufrufen
2. Unterscheidung:

   * Button Evaluation
   * Axis Evaluation
3. Zustand aktualisieren:

   * `wasActive → IsActive`
4. Events auslösen bei Transitionen

---

### 3️⃣ Consumption Check 🛑

* Wenn `Consumed == true`:

  * sofortiger Abbruch der Map-Auswertung
  * niedrigere Prioritäts-Maps werden blockiert

---

### ⚠️ Fehlerverhalten

* Doppelte Action-Registrierung:

  * Warning Log
  * bestehende Action wird wiederverwendet
* Destroyed Maps:

  * werden komplett übersprungen

---

## 🔗 Dependencies

| Dependency                                            | Rolle                              |
| ----------------------------------------------------- | ---------------------------------- |
| `InputAnalyzer`                                       | liefert Frame-State                |
| `InputRegistry`                                       | steuert komplette Evaluation       |
| `ILogger`                                             | Debug & Lifecycle Logs             |
| `InputBinding` (alle Varianten)                       | konkrete Binding-Implementierungen |
| `KeyCode / MouseButton / GamepadButton / GamepadAxis` | Device-Enums                       |

---

## 📝 Notes

* ⚡ `Evaluate()` ist vollständig **allocation-free**
* 🎯 `AxisChangeEpsilon = 0.001f` filtert Floating-Noise (nicht konfigurierbar)
* 📦 `InputActionMap` nutzt:

  * `Dictionary<string, InputAction>` → O(1) Lookup
  * `List<InputAction>` → deterministische Iteration
* ♻️ `Reset()` muss vor Szenenwechseln aufgerufen werden
* 🚫 `Destroy()` ist **irreversibel**
* 🔄 `Consumed` wird pro Frame in `Evaluate()` zurückgesetzt (nicht global)

---

## 🧩 Design Hinweis

Dieses System ist bewusst so gebaut, dass:

* Gameplay niemals Input-Details kennt
* Input vollständig datengetrieben ist
* Prioritäten & Blocking deterministisch bleiben
* Hot Path keinerlei Garbage erzeugt

---
