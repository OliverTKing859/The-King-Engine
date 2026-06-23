# 🎛️ Input Context Subsystem Dokumentation

## 🧩 Subsystem Class Overview

* `IInputContext` — Abstraktion eines benannten Input-Kontexts
* `IInputContextService` — Verwaltung und Runtime-Switching von Contexts
* `InputContext` — Konkrete Implementierung eines Contexts (Gruppierung von Action Maps)
* `InputContextManager` — Steuert Lifecycle und Map-Aktivierung über das Registry-System
* `InputContextHandle` — Value-Type Identifier für Dictionary Lookup

---

## 🧠 Summary

Das Input Context Subsystem bildet eine **logische Schicht über Input Action Maps** und gruppiert diese zu benannten Runtime-Kontexten.

👉 Ziel: Mehrere Input Maps gemeinsam aktivieren/deaktivieren, abhängig vom aktuellen Spielzustand.

Beispiel:

* 🎮 Gameplay
* 🖥️ UI
* 📜 Menu

---

### 💡 Problem das gelöst wird

Ohne Context-System müsste jede Map einzeln verwaltet werden → das führt zu:

* verteilter Zustandslogik
* hoher Kopplung zwischen Systemen
* schwer wartbarem Input-State-Handling

👉 Lösung:
Ein einzelner `EnableContext / DisableContext` ersetzt viele manuelle Map-Toggles.

---

## 🎯 Responsibilities

* Registrierung benannter Input Contexts mit zugehörigen Action-Map-Namen
* Aktivierung eines Contexts → aktiviert alle Maps über `InputRegistry`
* Deaktivierung eines Contexts → deaktiviert alle zugehörigen Maps
* Schutz vor doppelter Registrierung
* Logging aller State-Transitions für Debugging

---

### 🚫 Nicht-Verantwortlichkeiten

* Keine Ownership von Action Maps
* Keine Definition von Bindings oder Actions
* Kein exklusives Context-Switching (additives System!)
* Kein Input Device Management
* Kein Event Processing oder Raw Input Handling
* Keine Serialisierung oder Persistenz von Context State

---

## 📥📤 Inputs / Outputs

### 📥 Inputs

| Input                | Quelle                        |
| -------------------- | ----------------------------- |
| `InputContextHandle` | Gameplay / UI / Engine Caller |
| `string[] mapNames`  | Registrierung beim Startup    |
| `InputRegistry`      | Dependency Injection          |
| `ILogger`            | Logging System                |

---

### 📤 Outputs

| Output    | Beschreibung                             |
| --------- | ---------------------------------------- |
| Map State | `Enable()` / `Disable()` auf Action Maps |
| Logs      | Debug / Warning via `ILogger`            |

---

## ⚙️ Pipeline

### 🏗️ Registrierung (Startup)

1. `RegisterContext(handle, mapNames)`
2. Prüfen: Handle bereits vorhanden?

   * ⚠️ Ja → Warning + Skip
3. `InputContext` erstellen
4. In `Dictionary<InputContextHandle, InputContext>` speichern

---

### ▶️ Context aktivieren (Runtime)

1. `EnableContext(handle)`
2. Context aus Dictionary auflösen

   * ⚠️ fehlt → Warning + Return
3. Iteriere `MapNames`
4. Maps aus `InputRegistry` holen

   * ⚠️ fehlt → Warning + Skip
5. `map.Enable()` aufrufen
6. Debug Log ausgeben

---

### ⏹️ Context deaktivieren (Runtime)

Gleiche Pipeline wie Enable, aber:

👉 `map.Disable()` statt `Enable()`

---

## 🔗 Dependencies

| Dependency                     | Rolle                              |
| ------------------------------ | ---------------------------------- |
| `InputRegistry`                | Liefert Action Maps per Name       |
| `ILogger`                      | Debug & Lifecycle Logging          |
| `InputContextHandle`           | Typed Dictionary Key               |
| `IInputContext / InputContext` | Datencontainer für Map-Gruppierung |

---

## 📝 Notes

* 🔁 **Additives System:** Contexts deaktivieren sich nicht gegenseitig automatisch
* 🚀 **Startup-only Registration:** Contexts sollten nur beim Initialisieren erstellt werden
* ⚡ **Handle statt String:** `InputContextHandle` reduziert String-Vergleiche im Hot Path
* ⚠️ **Fehlertoleranz:** Fehlende Maps → Warning, aber kein Crash
* 🧩 Teilaktivierung ist erlaubt (robustes Design statt strict failure)

---

## 🧠 Design Hinweis

Dieses System ist bewusst so gebaut, dass:

* Gameplay State Input kontrolliert (nicht umgekehrt)
* Input Maps sauber gruppiert werden
* State Changes deterministisch und nachvollziehbar bleiben
* Runtime Switching ohne Kopplung an einzelne Systeme möglich ist

---
