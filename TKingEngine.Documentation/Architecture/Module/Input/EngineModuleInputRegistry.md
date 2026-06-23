# 🧭 Input Registry Subsystem Dokumentation

## 🧩 Subsystem Class Overview

* `IInputRegistry` — Öffentliches Registrierungs-Interface (Bootstrap API)
* `InputRegistry` — Konkrete Implementierung zur Verwaltung aller `InputActionMap` Instanzen

---

## 🧠 Summary

Das `InputRegistry` Subsystem ist die **zentrale Instanz zur Verwaltung aller Input Action Maps** innerhalb der Input-Pipeline.

👉 Es bildet den globalen Orchestrator für Input-Evaluation und Map-Lifecycle.

---

### 💡 Ziel / Problem

Ohne Registry-System wären Input Maps:

* verteilt über mehrere Systeme
* ohne feste Prioritätslogik
* ohne deterministische Auswertungsreihenfolge

👉 Lösung:
Ein zentraler Registry-Point mit klarer Priorisierung und kontrollierter Evaluation pro Frame.

---

## 🎯 Responsibilities

* Erstellung und Speicherung von `InputActionMap` Instanzen anhand eines Namens
* Sicherstellung einzigartiger Map-Namen
* Aufbau eines **deterministischen Sortiercaches**:

  * Priorität (↓ absteigend)
  * Erstellungsreihenfolge (↑ aufsteigend)
* Cache-Invaliderung via `dirty` Flag bei Änderungen
* Frame-basierte Evaluation aller Maps
* Early-Exit bei konsumierten Inputs
* Globale Action-Lookups via `GetAction`
* Vollständiger Registry Reset via `Clear`

---

### 🚫 Nicht-Verantwortlichkeiten

* Kein Zugriff auf Raw Input State
* Kein direktes Polling von Hardware → delegiert an `InputAnalyzer`
* Keine Runtime Input Queries (→ das ist Aufgabe von `IInput`)
* Kein Event Dispatching ins Engine Event System
* Keine Context-Logik (aktuell Stub)
* Keine Memory Ownership über Actions außerhalb ihrer Maps

---

## 📥📤 Inputs / Outputs

### 📥 Inputs

| Quelle            | Beschreibung                     |
| ----------------- | -------------------------------- |
| `ILogger`         | Logging für Debug / Warn / Error |
| `name + priority` | Map-Erstellungsparameter         |
| `InputAnalyzer`   | Frame-State für Evaluation       |

---

### 📤 Outputs

| Output            | Beschreibung                        |
| ----------------- | ----------------------------------- |
| `IInputActionMap` | Rückgabe bei Erstellung oder Lookup |
| `InputAction?`    | Globale Action-Suche                |
| Evaluation Result | Map-Level Consumption (Break Chain) |

---

## ⚙️ Pipeline

---

### 🔄 Per-Frame Execution (`Process`)

1. Prüfen des `dirty` Flags
   → falls true: `RebuildSortedMaps()`

2. Iteration über `sortedMaps`

   * Reihenfolge: **Priority ↓**

3. Skip falls:

   * Map disabled

4. Evaluation:

   * `map.Evaluate(analyzer)`

5. Early Exit:

   * wenn `true` → Input wurde konsumiert → weitere Maps werden übersprungen

---

### 🏗️ Map Erstellung

1. Validierung des Namens:

   * nicht null
   * nicht whitespace

2. Existenzprüfung:

   * Map bereits vorhanden → Rückgabe der existierenden Instanz

3. Erstellung:

   * neue `InputActionMap(priority, creationCounter)`

4. Registrierung:

   * Eintrag in Dictionary

5. Cache invalidieren:

   * `dirty = true`

---

### 🔃 Cache Rebuild (`RebuildSortedMaps`)

1. `sortedMaps.Clear()`
2. Kopie aller Maps aus Dictionary
3. Sortierung:

   * Priority (↓)
   * CreationIndex (↑)
4. `dirty = false`

---

## 🔗 Dependencies

| Dependency           | Rolle                                 |
| -------------------- | ------------------------------------- |
| `ILogger`            | Logging & Diagnostics                 |
| `InputActionMap`     | Kernobjekt der Registry               |
| `InputAnalyzer`      | Frame Input State Provider            |
| `InputAction`        | Ergebnisobjekt globaler Lookups       |
| `IInputActionMap`    | Externe API-Sicht                     |
| `InputContextHandle` | (Stub) zukünftige Context-Integration |

---

## 📝 Notes

* ⚡ **Deterministische Auswertung:** Priority ↓ + CreationOrder ↑ garantiert stabile Reihenfolge
* 🔁 **Dirty Cache System:** Sortierung nur bei Änderungen (Performance-Optimierung)
* 🛑 **Early Exit Behavior:** Erstes konsumiertes Map stoppt gesamte Pipeline
* 🔒 **Bootstrap-Only Interface:** `IInputRegistry` darf NICHT in Gameplay gehalten werden
* 🚧 **Context System:** aktuell nur vorbereitet (Stub)
* ⚠️ **GetAction ist teuer:** kein Hot-Path Use erlaubt

---

## 🧠 Design Insight

Dieses System ist bewusst als **Single Source of Truth für Input Maps** gebaut:

* zentrale Kontrolle über Prioritäten
* deterministische Execution Order
* klare Trennung zwischen Registrierung und Runtime-Query
* keine versteckte Kopplung zwischen Gameplay-Systemen

---
