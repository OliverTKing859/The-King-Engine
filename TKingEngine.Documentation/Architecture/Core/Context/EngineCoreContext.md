# 🧠 Engine Context Dokumentation

## 🧩 Subsystem-Klassenübersicht

* ⚙️ `EngineContext`
* 🧩 `EngineModuleContext`
* 📜 `IEngineModuleContext`
* 🧱 `IEngineModule`

---

## 🧠 Zusammenfassung

Das **Engine Context System** bildet die zentrale Laufzeit-Schnittstelle der Engine für geteilte Systeme und registrierte Module.

Es existiert, um **versteckte Abhängigkeiten zu eliminieren** und alle Runtime-Zugriffe **explizit, kontrolliert und injizierbar** zu machen.

---

### ⚙️ Zwei Kernkomponenten

#### 🧠 `EngineContext`

Sammelt alle globalen, geteilten Engine-Services an einem einzigen, leichtgewichtigen Zugriffspunkt für den `EngineLoop`.

Beispiele:

* ⏱️ Zeit-Systeme (`ITime`, `IFixedTime`)
* 📡 Event-System (`IEventBus`)
* 🪟 Window / Plattform-Manager

👉 Ziel: zentraler Runtime-Zugriff ohne globale Singletons

---

#### 🧩 `EngineModuleContext`

Ein typisiertes Registry-System für alle zur Laufzeit registrierten `IEngineModule` Instanzen.

👉 Ermöglicht:

* Registrierung von Modulen
* Typbasierte Auflösung
* sichere Laufzeit-Abfragen

---

## 🧭 Verantwortlichkeiten

### ✅ Das Context-System ist verantwortlich für:

* 🧠 Aggregation globaler Engine-Services (`EngineContext`)
* 🧩 Registrierung und Auflösung von Modulen (`EngineModuleContext`)
* 🔍 Bereitstellung sicherer Lookup-Methoden:

  * `Get<T>()`
  * `TryGet<T>()`
  * `Has<T>()`

---

### ❌ Nicht verantwortlich für:

* 🚀 Steuerung des Engine-Loops
* 🧱 Lebenszyklus von Subsystemen
* ⚡ Ressourcenverwaltung (GPU, Audio, Physics etc.)
* 🎮 Gameplay-Logik
* 🔄 Initialisierungsreihenfolge der Engine

---

## 📥 Eingaben / 📤 Ausgaben

### 📥 Inputs

* 📡 `IEventBus` → Event-System (Constructor Injection)
* ⏱️ `ITime` → Frame-basierte Zeitmessung
* ⏳ `IFixedTime` → deterministische Simulation
* 🪟 `WindowManager` → Plattform-/Fenstersteuerung
* 🧩 `IEngineModule` → registrierte Module während Bootstrap

---

### 📤 Outputs

* 🧠 Zugriff auf globale Engine-Services über `EngineContext`
* 🧩 Aufgelöste Module über `EngineModuleContext.Get<T>()`
* 🔎 Sichere Existenzprüfung via `Has<T>()` / `TryGet<T>()`

---

## 🔁 Pipeline

🚫 **Nicht anwendbar**

> Das Context-System ist **passiv** und besitzt keinen eigenen Lifecycle oder mehrstufige Ausführungslogik.

Es handelt sich ausschließlich um:

* 🧠 Datenaggregation
* 🧩 Registry-Zugriff
* 🔍 Lookup-System

---

## 🔗 Abhängigkeiten

| Abhängigkeit              | Quelle                                            |
| ------------------------- | ------------------------------------------------- |
| 📡 `IEventBus`            | `TKingEngine.Abstractions.Engine.Core.Event`      |
| ⏱️ `ITime`                | `TKingEngine.Abstractions.Engine.Core.Time`       |
| ⏳ `IFixedTime`            | `TKingEngine.Abstractions.Engine.Core.Time`       |
| 🪟 `WindowManager`        | `TKingEngine.Core.Window`                         |
| 🧱 `IEngineModule`        | `TKingEngine.Abstractions.Engine.Modules`         |
| 🧩 `IEngineModuleContext` | `TKingEngine.Abstractions.Engine.Modules.Context` |

---

## 🧾 Design Hinweise

* 🔒 `EngineContext` ist `sealed` → keine Vererbung erlaubt
* 🧩 `EngineModuleContext` basiert auf `Dictionary<Type, IEngineModule>`
* ⚡ Lookup ist O(1) durch Typ-Key Mapping
* 💥 `Get<T>()` wirft Exception bei fehlendem Modul
* 🟢 `TryGet<T>()` ist der sichere Zugriffspfad
* 🚫 Kein globaler Zustand, keine statischen Zugriffe
* 🧠 Zugriff ist ausschließlich für Engine-Thread vorgesehen

---

## 🧠 Architekturprinzip

> 🧠 EngineContext = globale Services (Zeit, Events, Plattform)
> 🧩 ModuleContext = registrierte Engine-Bausteine
> 🚫 Keine Logik, keine Ownership, keine Lifecycle-Verantwortung

---

## 🏛️ Kernidee

> Der Context ist **kein System**, sondern ein **Zugriffsvertrag**.

Er beantwortet nicht:

* „Wie funktioniert etwas?“

sondern nur:

* „Wo finde ich etwas zur Laufzeit?“
