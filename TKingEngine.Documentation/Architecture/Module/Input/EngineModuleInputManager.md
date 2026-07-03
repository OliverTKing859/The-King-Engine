# 🎮 Input Manager Subsystem Dokumentation

## 🧩 Subsystem Class Overview

* `InputActionHandle` — `TKingEngine.Abstractions.Input.Action.Handle`
* `IInput` — `TKingEngine.Abstractions.Input`
* `InputQueryService` — `TKingEngine.Modules.Input`
* `InputManager` — `TKingEngine.Modules.Input`

---

## 🧠 Summary

Das Input Manager Subsystem verbindet **rohe physische Geräteeingaben** mit **high-level Gameplay Action Queries**.

---

### 💡 Ziel

Gameplay-Code soll niemals direkt mit Hardware-Input arbeiten.

Stattdessen werden Aktionen wie:

* 🎯 `Jump`
* ⚔️ `Attack`
* 🧭 `Interact`

über eine stabile, typenbasierte API abgefragt – unabhängig vom Eingabegerät.

---

### 🧩 Problem das gelöst wird

Ohne dieses System gäbe es:

* direkte Keyboard-/Gamepad-Abfragen im Gameplay
* string-basierte Lookups zur Laufzeit
* keine zentrale Frame-Kontrolle von Input-State

👉 Lösung:

* compile-time sichere Handles
* zentraler Frame Lifecycle
* einheitliche Action-Abstraktion

---

## 🎯 Responsibilities

* 🎮 Device Polling pro Frame (`InputManager`)
* ⏱️ Frame Lifecycle Management (Buffering / Commit / EndFrame)
* 🧠 Input Analyse (Held / DoublePress / LongPress)
* 🗺️ Evaluation aller Action Maps via Registry
* 🔐 Compile-Time sichere Action Referenzen (`InputActionHandle`)
* 🧾 High-Level Query API via `InputQueryService` (`IInput`)
* 🎛️ Context-basierte Map Aktivierung / Deaktivierung
* 💾 Action-Caching (Handle + String basierte Zugriffe)

---

### 🚫 Nicht-Verantwortlichkeiten

* Kein Rendering / GPU Ownership
* Keine Gameplay-Logik oder Reaktion auf Input
* Keine Physik- oder Simulationseinbindung
* Kein Window- oder OS-Event Management
* Kein Device Lifecycle Management über Setup hinaus
* Keine Persistenz von Bindings

---

## 📥📤 Inputs / Outputs

### 📥 Inputs

* `IInputDevice.Poll()` — rohe Device-Daten pro Frame
* `delta (double)` — Frame Time vom Engine Tick
* `InputActionHandle` / `string` — Action Identifiers
* `InputContextHandle` + Map Names — Context Steuerung

---

### 📤 Outputs

* `bool` Zustände:

  * `JustPressed`
  * `IsHeld`
  * `JustReleased`
  * `IsDoublePressed`
  * `IsLongPressed`

* 🧾 Frame Snapshot:

  * Current → Previous State Commit

* 🎛️ Context-gesteuerte Map Aktivierung

---

## ⚙️ Pipeline

---

### 🔄 InputManager.TickPre (Frame Start)

1. ⏱️ Delta Time akkumulieren
2. 🎮 Devices pollen (index-based, allocation-free loop)
3. 🧠 InputAnalyzer.Update(delta, time)
   → erkennt Gestures & State Transitions
4. 🗺️ InputRegistry.Process(analyzer)
   → bewertet alle Action Maps
5. 📸 InputState.CommitFrame()
   → current → previous Snapshot

---

### 🔚 InputManager.TickPost (Frame End)

6. 🧾 InputState.EndFrame()
   → One-Shot Flags finalisieren (`JustPressed`, etc.)

---

### 🎯 Query Pipeline (Gameplay → InputQueryService)

#### 🔐 Handle-basierte Abfrage

```
InputActionHandle
→ Cache Lookup
→ InputRegistry.GetAction()
→ State Property
```

#### 🧾 String-basierte Abfrage

```
(mapName, actionName)
→ stringCache
→ InputRegistry.GetAction()
→ State Property
```

---

## 🔗 Dependencies

| Dependency                                      | Rolle                        |
| ----------------------------------------------- | ---------------------------- |
| `IInputDevice`                                  | Raw Device Polling           |
| `InputState`                                    | Frame Snapshot Storage       |
| `InputAnalyzer`                                 | Timing & Gesture Detection   |
| `InputRegistry`                                 | Action Map Evaluation        |
| `InputContextManager`                           | Context Switching            |
| `ILogger`                                       | Logging (nur InputManager)   |
| `IInitializable / IPreTickable / IPostTickable` | Engine Lifecycle Integration |

---

## 📝 Notes

* 🔐 `InputActionHandle` ist ein `readonly record struct`
  → value-based, allocation-free, Dictionary-safe

* ⚡ `InputQueryService` cached Actions dauerhaft
  → keine Cache-Invalidation nötig

* 🎯 Handle-based API ist **Standard für Gameplay**
  → String API nur für Tools / Debug / Dynamic Systems

* 🚀 `TickPre()` ist Hot Path
  → KEIN Logging erlaubt

* ⚠️ Reihenfolge ist kritisch:

  * `AttachDevices()` **vor** `Initialize()`

* 🧹 Beide:

  * `InputManager`
  * `InputQueryService`

  müssen sauber disposed werden

---

## 🧠 Architektur Hinweis

Dieses System bildet die **oberste Schicht der Input-Pipeline**:

```
Device → State → Analyzer → Registry → Manager → Query API → Gameplay
```

👉 Ziel:

* keine Device-Abhängigkeiten im Gameplay
* deterministische Frame-Verarbeitung
* stabile, cachebare Action-Handles
* maximale Performance im Hot Path

---
