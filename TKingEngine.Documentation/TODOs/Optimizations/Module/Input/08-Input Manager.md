# Input Manager Subsystem – Maintenance & Analysis Report

---

## ENGINE ARCHITECTURE RULES

### Layer Constraints

- Abstractions:
  - Must NOT reference any other layer

- Core:
  - Only depends on Abstractions

- Modules:
  - May depend on Core + Abstractions only

- Infrastructure:
  - Only depends on Abstractions
  - Acts as wrapper over external APIs (Silk.NET, Vulkan, etc.)

- Root:
  - Orchestrates everything
  - Must NOT directly depend on Infrastructure internals

---

## Subsystem Class Overview

- `InputActionHandle` — Abstractions Layer
- `IInput` — Abstractions Layer
- `InputQueryService` — Modules Layer
- `InputManager` — Modules Layer
- `InputRegistry` — Modules Layer *(Abhängigkeit, analysiert)*
- `InputAction` — Modules Layer *(Abhängigkeit, analysiert)*

- **Layer:** Module
- **Criticality:** Engine Core
- **Update Frequency:** Frame (TickPre / TickPost)

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `InputQueryService.cs` | 🔴 HIGH | Cache hält veraltete `InputAction`-Referenzen nach `registry.Clear()` | Nach `InputManager.Dispose()` → `registry.Clear()` werden alle `InputActionMap` zerstört, aber `handleCache` und `stringCache` zeigen weiterhin auf die alten `InputAction`-Instanzen | Cache nach `registry.Clear()` invalidieren oder in `Dispose()` sicherstellen, dass beide in korrekter Reihenfolge aufgeräumt werden |
| [ ] | `InputRegistry.cs` | 🔴 HIGH | `RegisterContext()` ist ein leerer Stub – tut still gar nichts | Methode ist nicht implementiert | Implementierung ergänzen oder `NotImplementedException` werfen damit Fehler nicht unbemerkt bleiben |
| [ ] | `InputActionHandle.cs` | 🟡 MEDIUM | Kein Null-Guard auf `map` und `action` im Konstruktor | Wird `null` übergeben, landen `null`-Keys im Dictionary → mögliche `NullReferenceException` beim Lookup | `ArgumentNullException.ThrowIfNullOrWhiteSpace()` im Konstruktor ergänzen |
| [ ] | `InputManager.cs` | 🟡 MEDIUM | Partial-Init-Risiko in `Initialize()` | Wenn `devices[i].Initialize()` für ein späteres Gerät wirft, sind frühere Geräte bereits initialisiert aber werden nicht bereinigt | Try/Catch pro Gerät mit Rollback oder klarer Dokumentation dass Geräte atomar initialisiert sein müssen |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [X] | `InputManager.cs` | 🔴 HIGH | `elapsedTime` ist `float` – Präzisionsverlust bei langen Sessions | `float` verliert ab ~4,6h (≈16.7M Sekunden) Subframe-Präzision, Inkremente werden still verworfen | Typ zu `double` ändern, Cast nur beim Weitergeben an `analyzer.Update()` |
| [ ] | `InputQueryService.cs` | 🟡 MEDIUM | `params string[] mapNames` in `RegisterContext` alloziert bei jedem Aufruf ein neues Array | `params`-Keyword erzwingt Heap-Allokation sofern kein Compiler-Inlining greift | Auf `ReadOnlySpan<string>` oder explizite Überladungen umstellen |
| [ ] | `InputRegistry.cs` | 🟢 LOW | Lambda in `RebuildSortedMaps` alloziert Delegate-Objekt bei jedem Aufruf | `sortedMaps.Sort((a, b) => ...)` erzeugt bei jedem Dirty-Rebuild eine Heap-Allokation | Statischen `IComparer<InputActionMap>` implementieren und als Feld halten |

---

## 3. ARCHITECTURAL ISSUES

- **`InputQueryService` implementiert sowohl `IInput` als auch `IInputRegistry`** — zwei unabhängige Verantwortlichkeiten in einer Klasse. Wenn das System wächst, sollten Query-Facade und Registry-Facade getrennt werden.
- **`InputRegistry.RegisterContext()` ist leer** — die Methode stammt aus einem Interface (`IInputRegistry`), die Implementierung fehlt vollständig. Das Context-System ist damit funktional tot, ohne dass ein Fehler signalisiert wird.

---

## 4. MEMORY / LIFECYCLE RISKS

- **`InputQueryService.Dispose()`** enthält keinen `disposed`-Guard. Mehrfaches Aufrufen oder Aufrufen nach Dispose ist ungeschützt. → `ObjectDisposedException`-Guard ergänzen.
- **`InputManager.Dispose()`** enthält keinen `disposed`-Guard. `TickPre`/`TickPost` können nach Dispose noch aufgerufen werden (keine Prüfung). → Guard-Flag `_disposed` ergänzen.
- **`GC.SuppressFinalize(this)`** fehlt in beiden `Dispose()`-Implementierungen (`InputQueryService`, `InputManager`). Laut `IDisposable`-Vertrag erforderlich, wenn keine Finalizer explizit ausgeschlossen werden.

---

## 5. SUMMARY

### Key Issues

| # | Datei | Problem | Risiko |
|:-:|:------|:--------|:------:|
| 1 | `InputQueryService.cs` | Stale Cache nach `registry.Clear()` | 🔴 |
| 2 | `InputRegistry.cs` | `RegisterContext()` stiller Stub | 🔴 |
| 3 | `InputManager.cs` | `elapsedTime` Float-Präzisionsverlust | 🔴 |
| 4 | `InputActionHandle.cs` | Kein Null-Guard → null-Keys im Dict | 🟡 |
| 5 | `InputManager.cs` | Partial-Init ohne Rollback | 🟡 |
| 6 | `InputQueryService.cs` | Kein disposed-Guard | 🟡 |
| 7 | `InputManager.cs` | Kein disposed-Guard | 🟡 |

### Risk Level des Subsystems

> **HOCH** — Der Cache-Bug und der stille Stub können zu nicht reproduzierbaren Laufzeitfehlern führen.  
> Der Float-Präzisionsverlust ist ein schleichender Bug, der erst nach langen Sessions auftritt.

### Empfohlene Prioritätsreihenfolge

1. `RegisterContext()` implementieren oder Exception werfen
2. Cache-Invalidierung nach `registry.Clear()` sicherstellen
3. `elapsedTime` → `double`
4. Null-Guards in `InputActionHandle`
5. `disposed`-Guards + `GC.SuppressFinalize` in beiden Dispose-Methoden
6. `params string[]` → `ReadOnlySpan<string>` / Überladungen
7. Statischer `IComparer` für `RebuildSortedMaps`