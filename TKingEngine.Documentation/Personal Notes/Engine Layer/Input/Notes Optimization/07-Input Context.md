# Input Context Subsystem – Maintenance & Analysis Report

## Subsystem Context

- **Layer:** Module (`TKingEngine.Modules`) + Abstractions (`TKingEngine.Abstractions`)
- **Criticality:** High
- **Update Frequency:** Event-driven (Context switches)

---

## Subsystem Class Overview

- `IInputContext` *(Abstractions)*
- `IInputContextService` *(Abstractions)*
- `InputContext` *(Modules)*
- `InputContextManager` *(Modules)*

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `InputContextManager.cs` | 🟡 MEDIUM | `RegisterContext` akzeptiert `params string[] mapNames` – ein leeres Array ist gültig und registriert einen Context ohne Maps, der danach lautlos keine Wirkung hat | Keine Validierung auf `mapNames.Length == 0` | Guard am Anfang von `RegisterContext`: `if (mapNames.Length == 0) { logger.Warn(...); return; }` |
| [ ] | `InputContextManager.cs` | 🟡 MEDIUM | `EnableContext` / `DisableContext` loggen „not found" als `Warn`, obwohl ein unregistrierter Handle auf einen Programmier-Fehler hinweist, nicht auf einen Laufzeitzustand | Falsche Log-Stufe | `logger.Error(...)` statt `logger.Warn(...)` verwenden, da ein unbekannter Handle ein definitiver Fehler ist |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `InputContext.cs` | 🟢 LOW | `List<string>` als interne Speicherstruktur – für eine nach der Konstruktion unveränderliche Liste unnötiger Overhead (Capacity-Resizing möglich) | `new List<string>(mapNames)` | `mapNames.ToArray()` + Rückgabe als `ReadOnlySpan` intern oder zumindest `string[]` mit `IReadOnlyList<string>`-Wrapper – vermeidet List-Overhead für eine fixe Menge |

---

## 3. ARCHITECTURAL ISSUES

- **`InputContextManager` referenziert `InputRegistry` direkt (Konkrete Klasse, nicht Interface)**
  `InputRegistry` ist eine konkrete Modul-Klasse. Die Abhängigkeit sollte über `IInputRegistry` aufgelöst werden.
  → Verstoß gegen das Prinzip *„Interfaces für alle externen Abhängigkeiten"* aus den Engine Design Rules.
  → **Fix:** Konstruktor-Parameter auf `IInputRegistry` ändern, `GetMap` muss im Interface vorhanden sein (prüfen).

- **`IInputContext` wird im `InputContextManager` nicht verwendet**
  `InputContext` ist typisiert als konkrete Klasse im `Dictionary<InputContextHandle, InputContext>`.
  `IInputContext` existiert, wird aber intern nicht genutzt.
  → Entweder `IInputContext` konsequent verwenden (`Dictionary<InputContextHandle, IInputContext>`) oder das Interface entfernen, wenn es keinen Mehrwert bietet.

---

## 4. MEMORY / LIFECYCLE RISKS

*Keine kritischen Risiken identifiziert.*

- `InputContextManager` implementiert kein `IDisposable` – ist korrekt, da keine unmanaged Ressourcen gehalten werden.
- `Dictionary` wächst nur bei `RegisterContext` – kein GC-Druck im Frame-Pfad.

---

## 5. SUMMARY

| # | Issue | Risk |
|---|-------|------|
| 1 | `InputRegistry` als konkrete Abhängigkeit statt Interface | 🔴 HIGH |
| 2 | `IInputContext` wird intern nicht verwendet – Interface ohne Wirkung | 🟡 MEDIUM |
| 3 | Fehlende Validierung für leere `mapNames` bei `RegisterContext` | 🟡 MEDIUM |
| 4 | Falsche Log-Stufe (`Warn` statt `Error`) bei unbekanntem Handle | 🟡 MEDIUM |
| 5 | `List<string>` für unveränderliche MapNames-Sammlung | 🟢 LOW |

**Gesamtrisiko des Subsystems:** 🟡 MEDIUM  
**Empfohlene Priorität:**
1. `InputRegistry` → `IInputRegistry` (Architektur-Korrektheit)
2. `IInputContext` konsistent einsetzen oder entfernen
3. Guard für leere `mapNames`
4. Log-Stufen korrigieren
5. `List<string>` → `string[]` (optional, Low Priority)