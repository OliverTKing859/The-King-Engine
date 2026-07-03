# 🧠 Engine Loop Dokumentation

## 🧩 Subsystem Übersicht

* `EngineLoop`
* `EngineLoopBuilder`
* `EngineLifecycle`
* `IEngineLoopBuilder`

---

## 📌 Zusammenfassung

Der **Engine Loop** ist das zentrale Steuerungssystem der gesamten Engine-Execution.

Er verbindet:

* 🌍 Plattform-Events (Silk.NET Window)
* ⚙️ Engine Lifecycle Phasen
* 🧠 deterministische Frame-Logik

👉 Ziel:
Ein **einziger, klar definierter Einstiegspunkt pro Frame**, der alle Systeme in exakt definierter Reihenfolge ausführt.

---

## 🎯 Verantwortlichkeiten

* 🔌 Abonnieren von nativen Window-Events:

  * `Loaded`
  * `Updated`
  * `Rendered`
  * `OnResize`
  * `OnClose`

* ⏱️ Steuerung des Fixed-Timestep Systems (über `EngineContext.FixedTime`)

* 🔄 Orchestrierung aller Lifecycle-Phasen:

  * Init
  * PreTick
  * Update (Fixed + Variable)
  * PostTick
  * Render
  * Dispose

* 🧩 Bereitstellung einer Registrierungs-API (`EngineLoopBuilder`)

* 🧨 Sauberes Beenden aller Systeme (Reverse Order Disposal)

---

## ❌ Nicht-Verantwortlichkeiten

* Keine Ownership von Rendering Ressourcen 🎨
* Keine Game-Logik 🕹️
* Kein Besitz der `IGame`-Implementierung (nur Aufruf von `Update`)
* Kein Window Creation / Plattform Setup 🌍
* Keine eigene Fixed-Timestep Berechnung (nur Nutzung von `EngineContext.FixedTime`)
* Kein EventBus Routing für Resize Events (zukünftige Erweiterung)

---

## 🔌 Inputs / Outputs

### 📥 Inputs

| Quelle                       | Daten                                                  |
| ---------------------------- | ------------------------------------------------------ |
| 🌍 Plattform Window          | `Loaded`, `Updated`, `Rendered`, `OnResize`, `OnClose` |
| ⏱️ `EngineContext.Time`      | Frame Delta Time                                       |
| ⏱️ `EngineContext.FixedTime` | Fixed Tick & Alpha Interpolation                       |
| 🎮 `IGame`                   | Game Update Entry Point                                |
| 🧩 `IEngineLoopBuilder`      | Systemregistrierung beim Startup                       |

---

### 📤 Outputs

| Ziel                 | Daten                                  |
| -------------------- | -------------------------------------- |
| ⚙️ `EngineLifecycle` | Lifecycle Phase Dispatch               |
| 🎮 `IGame`           | `Update(deltaTime)`                    |
| 🪵 Logger            | Startup / Frame / Shutdown Diagnostics |

---

## 🔄 Pipeline (Frame Execution Flow)

### 🚀 1. OnLoad *(einmalig)*

* Fenster zentrieren
* `EngineLifecycle.InitializeAll()`
  → alle `IInitializable` Systeme werden gestartet

---

### 🔁 2. OnUpdate *(pro Frame – variabel)*

* `Time.BeginFrame(delta)`

* `EngineLifecycle.TickPre(dt)`

  * Input
  * Time Sync
  * Pre-Simulation Logik

* 🎮 `IGame.Update(dt)` *(variable Game Logic)*

* ⏱️ `FixedTime.ConsumeFixedTicks()` → **N Iterationen**

  * `EngineLifecycle.TickUpdate(fixedDt)`
  * Deterministische Simulation

* `EngineLifecycle.TickPost(dt)`

  * Dirty Flags
  * Mesh Updates
  * State Flush

---

### 🎨 3. OnRender *(pro Frame)*

* `FixedTime.GetInterpolationAlpha()`
* `EngineLifecycle.Render(alpha)`
  → alle `IRenderable` Systeme

---

### 🧨 4. OnClose *(einmalig)*

* `EngineLifecycle.DisposeAll()`
  → alle Systeme in **Reverse Registration Order**

---

## 🔗 Abhängigkeiten

| Dependency           | Quelle                     |
| -------------------- | -------------------------- |
| `EngineContext`      | `TKingEngine.Core`         |
| `EngineLifecycle`    | `TKingEngine.Core`         |
| `IGame`              | `TKingEngine.Abstractions` |
| `ILogger`            | `TKingEngine.Abstractions` |
| Lifecycle Interfaces | `TKingEngine.Abstractions` |
| Silk.NET Window      | Plattform Layer            |

---

## 🧠 Wichtige Designregeln

* 🧵 **Alles läuft im Main Thread**
* ⏱️ Fixed Ticks können **0..N pro Frame** sein
* 🧨 Dispose läuft strikt in **Stack-Unwind Reihenfolge**
* 🔌 `EngineLoopBuilder` ist **stateless Forwarder**
* 🧩 Systeme dürfen mehrere Interfaces gleichzeitig implementieren

---

## 🧬 Design Intention

Der Engine Loop ist absichtlich so aufgebaut, dass:

* Execution vollständig deterministisch bleibt
* Plattform-Code niemals Engine-Logik beeinflusst
* Frame-Verarbeitung vollständig nachvollziehbar ist
* Simulation und Rendering sauber getrennt bleiben

---

👉 Kurz gesagt:

> Der Engine Loop ist der **Taktgeber der Realität der Engine**.
> Alles passiert hier — aber nichts entscheidet hier.
