# EngineLoop Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

This subsystem belongs to:
- Layer: Core
- Criticality: Engine Core
- Update Frequency: Frame (OnUpdate, OnRender), Event-driven (OnLoad, OnResize, OnClose)

---

# OUTPUT FORMAT

## Subsystem Class Overview

- `EngineLoop` — Treibt die Haupt-Engine-Loop an, abonniert Window-Events und orchestriert Lifecycle-Phasen sowie `IGame`-Updates pro Frame.
- `EngineLoopBuilder` — Registrierungs-Interface für Systeme in der Lifecycle-Pipeline; leichte Weiterleitungsschicht über `EngineLifecycle`.

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `EngineLoop.cs` | 🟡 MEDIUM | `game.Update(dt)` wird **vor** den Fixed-Ticks aufgerufen, erhält aber denselben `dt` wie Pre/Post-Tick. Die Spiellogik könnte inkonsistenten Zustand sehen, wenn Fixed-Ticks Zustandsänderungen vornehmen, auf die `game.Update` eigentlich angewiesen ist. | Aufruf-Reihenfolge: `game.Update` → `TickUpdate × N` statt umgekehrt. | Reihenfolge klären: entweder `game.Update` nach allen Fixed-Ticks aufrufen, oder `IGame` explizit in Pre/Fixed/Post-Phasen aufteilen. |
| [ ] | `EngineLoop.cs` | 🟡 MEDIUM | `OnRender` ignoriert den `delta`-Parameter komplett. Wenn `GetInterpolationAlpha()` intern keinen Frame-Delta berücksichtigt, bleibt die Render-Interpolation unvollständig. | `delta` wird empfangen, aber nicht an `context.FixedTime` weitergeleitet. | Prüfen ob `context.FixedTime` den Render-Delta benötigt; andernfalls Parameter als `_` kennzeichnen (`void OnRender(double _)`) um die Absicht zu dokumentieren. |
| [ ] | `EngineLoop.cs` | 🟢 LOW | `OnResize` ist als Event-Handler registriert, führt aber nichts aus. Ein registrierter, toter Event-Handler kann in Debugging-Sessions zu Verwirrung führen, falls man nach Resize-Logik sucht. | Bewusst als Future-TODO belassen, aber kein Guard-Kommentar im Event-Abo selbst. | Entweder Handler deregistrieren bis zur Implementierung (`context.Window.OnResize -= OnResize`) oder einen `logger.Debug`-Eintrag hinzufügen, damit Resize-Events nachvollziehbar sind. |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `EngineLoop.cs` | 🟡 MEDIUM | Fixed-Tick-Schleife mit `for (int i = 0; i < ticks; i++)` ist korrekt (index-basiert, kein LINQ). Kein Problem hier — nur Bestätigung der Konformität mit Performance Rules. | — | — (konform) |
| [ ] | `EngineLoop.cs` | 🟢 LOW | `(float)context.Time.DeltaTime` cast passiert jeden Frame und wird `dt` zugewiesen, aber `game.Update(dt)` und `Lifecycle.TickPre/Post(dt)` empfangen denselben Cast-Wert. Kein echtes Problem, aber der Cast könnte direkt im Aufruf-Parameter stehen, was klarer wäre. | Keine Auswirkung auf Performance. | Stilistisch: `var dt = (float)context.Time.DeltaTime;` ist gut so — keine Änderung nötig. |

> **Hinweis:** Keine kritischen Performance-Probleme identifiziert. Der Hot-Path (OnUpdate) ist allocations-frei, nutzt keine LINQ-Ausdrücke und iteriert index-basiert.

---

## 3. ARCHITECTURAL ISSUES

**EngineLoop (Core-Layer)** — Keine Layer-Verletzungen erkennbar. Abhängigkeiten zeigen korrekt auf:
- `TKingEngine.Abstractions` (ILogger, IGame, Vec2D)
- `TKingEngine.Core` (EngineContext, EngineLifecycle)

**EngineLoopBuilder (Core-Layer)** — Implementiert `IEngineLoopBuilder` aus `TKingEngine.Abstractions.Engine.Core.Loop` und registriert Systeme über `EngineLifecycle`. Korrekte Schichtung.

**Potenzielle Schwäche:** `EngineLoopBuilder` leitet alle Register-Aufrufe 1:1 an `EngineLifecycle` weiter, ohne eigene Logik. Dadurch ist er ein reiner Proxy. Falls `EngineLifecycle` direkt injizierbar ist, ist der Builder redundant. Er kann jedoch sinnvoll sein, wenn die Abstraktion (`IEngineLoopBuilder`) Teil einer öffentlichen API-Grenze ist, die externe Module nicht direkt auf `EngineLifecycle` zugreifen lässt — was architektonisch korrekt wäre.

**Empfehlung:** Dokumentieren, warum der Builder existiert (API-Isolierung), damit zukünftige Entwickler ihn nicht als unnötige Indirektion entfernen.

---

## 4. MEMORY / LIFECYCLE RISKS

**Kein `IDisposable` auf `EngineLoop`:** `EngineLoop` abonniert fünf Window-Events (`Loaded`, `Updated`, `Rendered`, `OnResize`, `OnClose`). Falls das Window-Objekt länger lebt als der Loop (z.B. bei Neustart-Szenarien), können die Event-Handler zu einem Memory Leak führen, weil das Window eine Referenz auf den Loop hält.

- **Risiko:** Mittel — nur kritisch bei Szenarien mit mehrfacher Loop-Instanziierung.
- **Empfehlung:** `EngineLoop` sollte `IDisposable` implementieren und in `Dispose()` alle Event-Abonnements abmelden:

```csharp
public void Dispose()
{
    context.Window.Loaded   -= OnLoad;
    context.Window.Updated  -= OnUpdate;
    context.Window.Rendered -= OnRender;
    context.Window.OnResize -= OnResize;
    context.Window.OnClose  -= OnClose;
}
```

**`EngineLoopBuilder` — keine Lifecycle-Risiken:** Der Builder hält nur eine Referenz auf `EngineLifecycle` und registriert Systeme. Keine eigenen Ressourcen.

**`DisposeAll()` in `OnClose()`:** Die Reihenfolge (Reverse-Registration) ist dokumentiert und korrekt. Kein Risiko erkennbar — basierend auf dem vorliegenden Code.

---

## 5. SUMMARY

### Key Issues

1. **Aufruf-Reihenfolge `game.Update` vs. Fixed-Ticks** — Potenziell inkonsistente Zustandsansicht für die Spiellogik. Architektonische Klärung nötig.
2. **Nicht genutzte Event-Deregistrierung** — `EngineLoop` meldet Events nicht ab; fehlendes `IDisposable` ist ein latentes Memory-Leak-Risiko.
3. **`OnRender` delta-Parameter ungenutzt** — Semantisch unklar; sollte explizit dokumentiert oder genutzt werden.
4. **`OnResize` ist toter Code** — Registrierter Handler ohne Funktion; sollte bis zur Implementierung deregistriert oder geloggt werden.

### Risk Level

**MEDIUM** — Die Subsystem-Logik ist grundsätzlich solide und architektonisch konform. Die identifizierten Punkte sind keine sofortigen Crashes, aber können zu schwer diagnostizierbaren Fehlern in bestimmten Szenarien führen.

### Recommended Priority Order of Fixes

1. 🟡 `IDisposable` auf `EngineLoop` implementieren + Event-Deregistrierung in `Dispose()`
2. 🟡 Aufruf-Reihenfolge `game.Update` / Fixed-Ticks absichern und dokumentieren
3. 🟢 `OnRender`-Delta explizit als `_` markieren oder nutzen
4. 🟢 `OnResize`-Handler deregistrieren oder mit `logger.Debug` versehen bis zur Implementierung