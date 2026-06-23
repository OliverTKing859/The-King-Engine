# ⚙️ EngineLifecycle Dokumentation

## 🧩 Subsystem Übersicht

* `EngineLifecycle`
* `IInitializable`
* `IPreTickable`
* `ITickable`
* `IPostTickable`
* `IRenderable`
* `IDisposable`

---

## 📌 Zusammenfassung

`EngineLifecycle` ist der zentrale **Execution-Dispatcher** der Engine.

Er definiert ein **deterministisches, strikt geordnetes Ausführungsmodell** für alle registrierten Systeme — von der Initialisierung bis zur finalen Freigabe von Ressourcen.

👉 Ziel:

* Keine unkontrollierte Update-Reihenfolge
* Keine versteckte Lifecycle-Logik in einzelnen Systemen
* Eine zentrale, nachvollziehbare Execution-Pipeline

---

## 🎯 Verantwortlichkeiten

* Registrierung von Systemen in phasenspezifischen Listen
* Ausführung aller Lifecycle-Phasen in fixer Reihenfolge:

  * Initialize
  * Pre-Tick
  * Tick (Update)
  * Post-Tick
  * Render
  * Dispose
* Sicherstellung von **Stack-Unwind Disposal (LIFO)**
* Logging & Debug-Tracking der Lifecycle-Ausführung

---

## ❌ Nicht-Verantwortlichkeiten

* Besitzt keine Systeme
* Steuert nicht den Game Loop selbst
* Keine Fixed-Step Logik (nur Ausführung!)
* Kein Memory Ownership Management
* Keine Kommunikation zwischen Systemen

---

## 🔌 Inputs / Outputs

### 📥 Inputs

| Quelle        | Typ                  | Beschreibung                           |
| ------------- | -------------------- | -------------------------------------- |
| Constructor   | `ILogger`            | Logging & Diagnostics                  |
| Game Loop     | `double delta`       | Frame-Zeit (Sekunden)                  |
| Game Loop     | `double alpha`       | Interpolation (0–1)                    |
| Registrierung | Lifecycle Interfaces | Systeme werden vor Runtime registriert |

---

### 📤 Outputs

| Ziel         | Beschreibung                       |
| ------------ | ---------------------------------- |
| Systeme      | Aufruf der Lifecycle-Methoden      |
| Logger       | Debug- & Statusmeldungen           |
| Engine State | Fortschritt der Lifecycle-Pipeline |

---

## 🔄 Pipeline (Execution Flow)

| Schritt | Methode           | Phase          | Beschreibung                                |
| ------- | ----------------- | -------------- | ------------------------------------------- |
| 1       | `InitializeAll()` | 🚀 Startup     | Initialisiert alle `IInitializable` Systeme |
| 2       | `TickPre(delta)`  | 🧠 Pre-Update  | Input, Time, vorbereitende Logik            |
| 3       | `Tick(delta)`     | ⚙️ Update      | Gameplay & Simulation (0..N Calls möglich)  |
| 4       | `TickPost(delta)` | 🧹 Post-Update | Cleanup, Flush, Sync                        |
| 5       | `Render(alpha)`   | 🎨 Render      | Rendering & UI Ausgabe                      |
| 6       | `DisposeAll()`    | 🧨 Shutdown    | Freigabe aller Ressourcen (Reverse Order)   |

---

## 🔗 Abhängigkeiten

| Dependency           | Quelle                                                  |
| -------------------- | ------------------------------------------------------- |
| Lifecycle Interfaces | `TKingEngine.Abstractions.Engine.Core.Lifecycle`        |
| Logger               | `TKingEngine.Abstractions.Engine.Infrastructure.Logger` |

---

## 🧠 Wichtige Regeln

* 🧵 Nur **Main Thread Execution**
* 🚫 Kein Multithreading im Lifecycle selbst
* 🔁 `InitializeAll()` und `DisposeAll()` dürfen **nur einmal** aufgerufen werden
* ⚠️ Systeme, die nach `InitializeAll()` registriert werden:

  * bekommen **kein Initialize mehr**
* 🔄 `DisposeAll()` läuft strikt in **umgekehrter Reihenfolge**

---

## 🧬 Design Intention

`EngineLifecycle` ist bewusst so gestaltet, dass:

* Execution vorhersehbar bleibt
* Debugging deterministisch ist
* Systeme austauschbar bleiben
* keine versteckte Reihenfolge-Logik entsteht

👉 Kurz gesagt:

> Die Engine entscheidet *wann* etwas passiert — nicht das System selbst.
