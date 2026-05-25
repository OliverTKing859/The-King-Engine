# EngineLifecycle Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

This subsystem belongs to:
- Layer: **Core**
- Criticality: **Engine Core**
- Update Frequency: **Frame** (TickPre, TickUpdate, TickPost, Render) + **Event-driven** (InitializeAll, DisposeAll)

---

## Subsystem Class Overview

- `EngineLifecycle` — Core dispatcher class
- `IInitializable` — Abstractions interface (Initialize phase)
- `IPreTickable` — Abstractions interface (PreTick phase)
- `ITickable` — Abstractions interface (Tick/fixed-step phase)
- `IPostTickable` — Abstractions interface (PostTick phase)
- `IRenderable` — Abstractions interface (Render phase)
- `IDisposable` — BCL interface (Disposal phase)
- `ILogger` — Abstractions interface (Diagnostics)

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | EngineLifecycle.cs | 🔴 HIGH | `InitializeAll` und `DisposeAll` können mehrfach aufgerufen werden — kein Guard vorhanden | Die Methoden sind `public` ohne Aufruf-Tracking; ein doppelter Aufruf führt zu doppelter Initialisierung bzw. doppelter Disposal aller registrierten Systeme | Ein `bool _initialized` / `bool _disposed` Flag einführen; bei erneutem Aufruf per `logger.Warn` und frühem Return absichern |
| [ ] | EngineLifecycle.cs | 🟡 MEDIUM | `DisposeAll` schlägt still fehl, wenn ein `IDisposable.Dispose()` eine Exception wirft — alle nachfolgenden Systeme werden nicht mehr disposed | Der Dispose-Loop hat kein try/catch um den einzelnen Dispose-Aufruf | Jeden Dispose-Aufruf in einen `try/catch` wrappen, Exception per `logger.Error` loggen und den Loop fortsetzen |
| [ ] | EngineLifecycle.cs | 🟡 MEDIUM | `Register(IInitializable)` und `Register(IDisposable)` sind durch Overload-Resolution schwer unterscheidbar, wenn ein System beide Interfaces implementiert | Ein System, das `IInitializable` und `IDisposable` implementiert, muss explizit gecasted werden — fehleranfällig für den Aufrufer | Methoden umbenennen: `RegisterInitializable` und `RegisterDisposable` (analog zu den anderen `RegisterXxx`-Methoden) |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | EngineLifecycle.cs | 🟢 LOW | `List<T>` als Backing-Store für Frame-Hot-Paths (TickPre, TickUpdate, TickPost, Render) erzeugt potenzielle Cache-Misses gegenüber Array | `List<T>` ist intern ein `T[]` mit Längen-Overhead und kann durch nachträgliche Registrierungen reallocieren | Nach der Registrierungsphase (nach `InitializeAll`) einmalig in feste `T[]`-Arrays umkopieren; danach keine Registrierungen mehr zulassen |
| [ ] | EngineLifecycle.cs | 🟢 LOW | `logger.Debug` / `logger.Info` in `InitializeAll` und `DisposeAll` erzeugen String-Interpolation (`$"..."`) auch wenn der Log-Level deaktiviert ist | String-Interpolation alloziert immer einen neuen `string`-Heap-Eintrag | Conditional-Logging-Pattern verwenden (z. B. `if (logger.IsDebugEnabled)`) oder `CallerArgumentExpression`-basiertes lazy logging |

---

## 3. ARCHITECTURAL ISSUES

Keine kritischen Architekturverletzungen feststellbar. Die Klasse liegt korrekt im `Core`-Layer, referenziert ausschließlich `Abstractions`-Interfaces (`ILogger`, `IInitializable`, `IPreTickable`, `ITickable`, `IPostTickable`, `IRenderable`) sowie `System.IDisposable` aus dem BCL — beides regelkonform.

**Kleinere Anmerkung:** Der Kommentar `// REGISTRIERUNG` ist auf Deutsch; alle anderen Kommentare und XML-Docs sind auf Englisch. Für Konsistenz sollte dies angeglichen werden.

---

## 4. MEMORY / LIFECYCLE RISKS

- **Doppelte Disposal:** Ohne Disposal-Guard (s. Bug-Analyse) können alle `IDisposable`-Systeme doppelt disposed werden, was zu `ObjectDisposedException` in den jeweiligen Systemen führen kann.
- **Keine Deregistrierung möglich:** Die Listen besitzen keine `Unregister`-Methode. Systeme, die dynamisch entfernt werden müssen (z. B. Hot-Reload), können nicht abgemeldet werden. Für den aktuellen Scope (keine dynamische Deregistrierung beschrieben) ist das akzeptabel, sollte aber dokumentiert sein.
- **Exception-Safety in DisposeAll:** Wie in der Bug-Analyse beschrieben, können Exceptions im Dispose-Loop zu orphaned unmanaged resources führen, wenn nachfolgende Systeme nicht disposed werden.

---

## 5. SUMMARY

### Key Issues

1. **Kein Lifecycle-Guard** für `InitializeAll` / `DisposeAll` — Mehrfachaufruf führt zu fehlerhaftem Systemzustand.
2. **Keine Exception-Isolation im Dispose-Loop** — ein fehlerhaftes System blockiert alle nachfolgenden Disposes.
3. **Überladungs-Ambiguität** bei `Register(IInitializable)` vs. `Register(IDisposable)` — fehleranfällig für Systeme, die beide Interfaces implementieren.
4. **Geringfügige Allokationen** durch String-Interpolation in Log-Calls (nur relevant bei sehr häufigem Init/Dispose-Cycling, in der Praxis vernachlässigbar).

### Risk Level

**MEDIUM** — Die Klasse ist architektonisch korrekt und im Normalbetrieb stabil. Die Risiken treten primär bei Fehlbenutzung (Mehrfachaufruf) oder Fehlverhalten registrierter Systeme (Exception in Dispose) auf.

### Recommended Priority Order of Fixes

1. 🔴 Lifecycle-Guard (`_initialized` / `_disposed` Flag) einführen
2. 🔴 Exception-Isolation pro Dispose-Aufruf (try/catch im Loop)
3. 🟡 `Register`-Overloads umbenennen (`RegisterInitializable` / `RegisterDisposable`)
4. 🟢 Post-Init Array-Freeze für Hot-Path-Listen (optional, je nach Systemgröße)
5. 🟢 Conditional Logging für String-Interpolation