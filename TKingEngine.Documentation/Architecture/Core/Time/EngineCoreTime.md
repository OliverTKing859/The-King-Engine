# ⏱️ Time Subsystem Dokumentation

## 🧩 Subsystem Übersicht

* `TimeManager` — Hauptimplementierung für variable & feste Zeit
* `ITime` — Interface für Frame-basierte Zeit (Variable Delta Time)
* `IFixedTime` — Interface für deterministische Fixed-Step Simulation

---

## 📌 Zusammenfassung

Das **Time Subsystem** ist das zentrale Zeitmodell der Engine.

Es trennt klar:

* 🎥 **Variable Zeit (Rendering / Frame Rate abhängig)**
* ⚙️ **Feste Zeit (Simulation / deterministisch)**

👉 Ziel:
Ein stabiles, hardware-unabhängiges Zeitverhalten für Simulation und Rendering.

👉 Problem, das gelöst wird:
Ohne zentrales Zeitmanagement wären:

* Physics instabil
* Gameplay nicht reproduzierbar
* Frame-Rate abhängig

---

## 🎯 Verantwortlichkeiten

* ⏱️ Tracking von Frame-Deltas (`DeltaTime`, `UnscaledDeltaTime`)
* 🧊 Clamping von Delta Time nach oben (Stabilitätsschutz)
* 📦 Akkumulieren von Zeit für Fixed-Step Simulation
* 🔁 Berechnung der Anzahl an Fixed Ticks pro Frame
* 🎨 Bereitstellung eines Interpolationsfaktors (`alpha`) für Rendering
* 📊 Zählen von Frames und Simulationsticks

---

## ❌ Nicht-Verantwortlichkeiten

* 🚫 Steuert nicht den Engine Loop
* 🚫 Keine Time Scaling / Slow Motion Systeme
* 🚫 Keine Event Dispatches
* 🚫 Keine subsystem-spezifischen Timer
* 🚫 Kein Zugriff auf Plattform-Zeitquellen (kommt extern rein)

---

## 🔌 Inputs / Outputs

### 📥 Inputs

| Input            | Typ      | Beschreibung                                    |
| ---------------- | -------- | ----------------------------------------------- |
| `rawDeltaTime`   | `double` | Zeit zwischen zwei Frames (vom Plattform-Layer) |
| `fixedDeltaTime` | `double` | Fixe Simulationszeit pro Tick (Standard: 1/60s) |

---

### 📤 Outputs

| Output                    | Typ      | Beschreibung                            |
| ------------------------- | -------- | --------------------------------------- |
| `DeltaTime`               | `double` | Geclampte Frame-Zeit                    |
| `UnscaledDeltaTime`       | `double` | Rohzeit ohne Skalierung                 |
| `FrameCount`              | `ulong`  | Anzahl gerenderter Frames               |
| `FixedDeltaTime`          | `double` | Dauer eines Fixed Ticks                 |
| `TickCount`               | `ulong`  | Anzahl ausgeführter Simulationsticks    |
| `ConsumeFixedTicks()`     | `int`    | Anzahl der Fixed Steps für diesen Frame |
| `GetInterpolationAlpha()` | `double` | Render-Interpolation `[0..1]`           |

---

## 🔄 Pipeline (Frame Timing Flow)

### 1️⃣ BeginFrame(rawDeltaTime)

* 🧊 Clamp:

  * Max Delta Time = `0.25s` (Stall-Schutz)

* 📥 Speichern:

  * `DeltaTime`
  * `UnscaledDeltaTime`

* 📊 Increment:

  * `FrameCount++`

* 📦 Akkumulator:

  * `accumulator += delta`

---

### 2️⃣ ConsumeFixedTicks()

* 🔁 Drain Akkumulator in festen Schritten

* ⚙️ Step-Größe = `FixedDeltaTime`

* 🧯 Safety Cap:

  * Max. `5 Ticks pro Frame` (Spiral-of-Death Schutz)

* 📊 Increment:

  * `TickCount++`

* 📤 Return:

  * Anzahl der Fixed Ticks

---

### 3️⃣ Fixed Simulation Loop *(extern)*

* Engine ruft Simulation-Systeme N-mal auf:

  * N = Ergebnis von `ConsumeFixedTicks()`

---

### 4️⃣ GetInterpolationAlpha()

* 🎨 Berechnung:

  ```
  alpha = accumulator / FixedDeltaTime
  ```

* Zweck:
  → Smooth Rendering zwischen zwei Simulation Steps

---

### 5️⃣ Reset() *(optional)*

* 🧹 Reset von:

  * FrameCount
  * TickCount
  * Accumulator

* 🧬 FIX:

  * `FixedDeltaTime` bleibt unverändert

---

## 🔗 Abhängigkeiten

| Dependency    | Typ       | Zweck                 |
| ------------- | --------- | --------------------- |
| `ITime`       | Interface | Variable Frame Time   |
| `IFixedTime`  | Interface | Fixed Simulation Time |
| `System.Math` | BCL       | Clamp Operationen     |

---

## 🧠 Wichtige Designregeln

* 🧵 Single Thread Only (Main Thread Engine Loop)
* 🧊 Delta Time wird immer begrenzt (Stabilitätsschutz)
* 🔁 Fixed Simulation ist deterministisch und unabhängig vom Render-Frame
* 🎨 Interpolation ist **nur Render-Verantwortung**
* 🚫 Kein externes System darf Time direkt manipulieren

---

## 🧬 Design Intention

Das Time System stellt sicher, dass:

* Simulation stabil bleibt 🧠
* Rendering flüssig bleibt 🎥
* Hardware keine Rolle spielt 🖥️
* Debugging reproduzierbar bleibt 🔍

---

👉 Kurz gesagt:

> Time ist die „physikalische Wahrheit“ der Engine —
> alles andere interpretiert sie nur.
