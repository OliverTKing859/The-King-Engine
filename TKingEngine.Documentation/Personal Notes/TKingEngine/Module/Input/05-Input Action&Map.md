# Input System — Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

| Property | Value |
|:---------|:------|
| Layer | Module |
| Criticality | High |
| Update Frequency | Frame |

---

## Subsystem Class Overview

- `InputActionType` *(Enum — Abstractions)*
- `IInputAction` *(Interface — Abstractions)*
- `IInputActionMap` *(Interface — Abstractions)*
- `InputAction` *(Class — Modules)*
- `InputActionMap` *(Class — Modules)*

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:-------------|:--------:|:--------|:------|:--------------|
| [ ] | `InputAction.cs` | 🔴 HIGH | `wasActive` und `IsActive` werden in `EvaluateAxis` in der falschen Reihenfolge gesetzt | `wasActive = IsActive` wird gesetzt **bevor** `IsActive = isActive` — identisch mit `EvaluateButton`. Aber in `EvaluateButton` ist das korrekt, weil `wasActive` den **alten** Stand braucht. In `EvaluateAxis` passiert dasselbe, ist also korrekt — **jedoch** werden `AxisStarted` und `AxisStopped` gegen `wasActive` geprüft, **bevor** `wasActive` aktualisiert wird. Das führt zu einem off-by-one wenn die Reihenfolge sich ändert. Aktuell funktioniert es, ist aber fragil. | `wasActive` sollte explizit am **Anfang** jeder Evaluate-Methode gesichert werden, nicht am Ende, um Leseklarheit und Fehlerresistenz zu gewährleisten. `bool previousActive = IsActive; // oben sichern` dann am Ende: `wasActive = previousActive;` |
| [ ] | `InputAction.cs` | 🟡 MEDIUM | `IsDoublePressed` und `IsLongPressed` werden im `default`-Branch von `EvaluateButton` nicht zurückgesetzt | Wenn der `Type` weder `DoublePress` noch `LongPress` ist, werden diese Flags am Anfang der Methode auf `false` gesetzt — das ist korrekt. Wenn aber der `Type` Wechsel zur Laufzeit auftreten würde (theoretisch), blieben alte Werte hängen. Kein akuter Bug, aber defensiv zu schließen. | Flags `IsDoublePressed = false` und `IsLongPressed = false` bereits oben in `EvaluateButton` setzen (vor dem Switch), wie es bereits getan wird — ✅ bereits korrekt. Kein Fix nötig, nur als dokumentierter Hinweis. |
| [ ] | `InputAction.cs` | 🟡 MEDIUM | `Triggered`-Event wird in `Held`-Branch nicht gefeuert | Im `Held`-Branch wird `isActive = true` gesetzt, aber `Triggered?.Invoke(this)` fehlt. Bei `Pressed` und `Released` wird das Event gefeuert. Ob das für `Held` gewollt ist, ist unklar — aber es ist inkonsistent. | Entweder explizit dokumentieren, dass `Held` kein `Triggered`-Event feuert, oder es konsistent ergänzen. Empfehlung: im `Held`-Branch das Event nur bei `JustPressed` feuern (Transition `false → true`). |
| [X] | `InputActionMap.cs` | 🟢 LOW | `GetAction(string mapName)` — Parametername `mapName` ist semantisch falsch | Der Parameter heißt `mapName`, sucht aber nach einem **Action**-Namen innerhalb der Map. | Parameter umbenennen in `actionName` für korrekte Semantik. |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:-------------|:--------:|:--------|:------|:--------------|
| [ ] | `InputAction.cs` | 🟡 MEDIUM | `EvaluateButton` verwendet `var bindings = buttonBindings` als lokale Kopie der Referenz — kein Problem, aber unnötig | `var bindings = buttonBindings` kopiert nur die Listenreferenz, nicht die Liste selbst. Kein GC-Druck, aber leicht irreführend. | Direkt `buttonBindings` im Loop verwenden oder als `readonly` span abbilden, wenn zukünftig auf `List → Array` migriert wird. |
| [ ] | `InputAction.cs` | 🟡 MEDIUM | `List<InputBinding>` und `List<GamepadAxisBinding>` für frame-kritische Hot-Loops | Im Frame-Update wird über `List<T>` iteriert. Bei kleinen, fixen Binding-Mengen ist ein `T[]`-Array cache-freundlicher und vermeidet den List-Overhead (bounds check, backing array indirection). | Nach der Registrierungsphase (Bootstrap) die Listen in Arrays konvertieren und für die Evaluation `T[]` statt `List<T>` verwenden. Alternativ: `CollectionsMarshal.AsSpan(list)` für zero-alloc span-Zugriff auf List-intern. |
| [ ] | `InputActionMap.cs` | 🟡 MEDIUM | `List<InputAction>` für frame-kritischen Evaluate-Loop | Gleiche Problematik wie oben. `actions` wird jeden Frame in `Evaluate` iteriert. | Nach dem Bootstrap `actions.ToArray()` cachen und für den Evaluate-Pfad das Array nutzen. |
| [ ] | `InputAction.cs` | 🟢 LOW | `Math.Clamp` und `MathF.Abs` — korrekt, keine Issues | Werden inline und allocation-frei verwendet. Kein Fix nötig. | — |

---

## 3. ARCHITECTURAL ISSUES

Keine kritischen Layer-Verletzungen festgestellt.

**Positive Befunde:**
- `IInputAction` und `IInputActionMap` liegen korrekt in `Abstractions`
- `InputAction` und `InputActionMap` liegen korrekt in `Modules`
- `InputActionType` liegt korrekt in `Abstractions`
- Kein Verweis aus `Abstractions` auf `Modules` oder `Infrastructure`
- Kein Microsoft DI, kein Reflection-DI
- `ILogger` wird per Konstruktor injiziert — korrekt

**Beobachtung:**

`InputActionMap.Evaluate` gibt `bool` zurück (Consumed-Signal), aber der Rückgabewert ist nur für `InputRegistry` relevant. Die Methode ist `internal` — das ist korrekt und verhindert einen Missbrauch aus dem Gameplayelayer. ✅

---

## 4. MEMORY / LIFECYCLE RISKS

| Risk | Class / File | Description |
|:-----|:-------------|:------------|
| ⚠️ Event Leak | `InputAction.cs` | `Triggered`, `AxisChanged`, `AxisStarted`, `AxisStopped` sind C#-Events. Wenn externe Systeme subscriben und nicht explizit desubscriben, entstehen bei `Reset()` keine Leaks — da `Reset()` alle Events auf `null` setzt. Aber: `Reset()` wird nur in `InputActionMap.Clear()` aufgerufen. Wenn ein externer Subscriber nach `Clear()` noch eine Referenz auf die `InputAction` hält, hält er auch die alten Delegates nicht mehr — da Events genullt wurden. ✅ Korrekt gelöst. |
| ⚠️ Destroy-Guard | `InputActionMap.cs` | `Destroy()` prüft `IsDestroyed` und setzt es danach — korrekt. `Evaluate` prüft `IsDestroyed` und returnt early — korrekt. Kein Double-Dispose-Risiko erkennbar. ✅ |
| ℹ️ Kein IDisposable | `InputAction.cs` / `InputActionMap.cs` | Beide Klassen implementieren kein `IDisposable`. Da keine unmanaged Ressourcen gehalten werden und Events per `Reset()` / `Clear()` bereinigt werden, ist das aktuell vertretbar. Sollten zukünftig native Handles oder Handles auf Input-Hardware hinzukommen, wäre `IDisposable` nachzurüsten. |

---

## 5. PLANUNG

### Fehlende Serialization/Deserialization Pipeline

Eine Komponente fehlt noch vollständig: die **Serialization/Deserialization Pipeline** für Input-Bindings.

Aktuell vorhanden:
- `Serialize()` in Bindings (laut Architekturkontext bekannt)

Noch nicht vorhanden, aber für persistentes Rebinding zwingend erforderlich:

```csharp
// Option A – Statische Fabrik-Methode auf InputBinding
InputBinding.Deserialize(SerializedBinding data);

// Option B – Dedizierter Serialisierer
InputBindingSerializer.Deserialize(SerializedBinding data) → InputBinding
```

**Ohne diese Pipeline ist es nicht möglich, Rebinding-Zustände persistent zu speichern oder zu laden** (z.B. in einer Konfigurationsdatei oder einem Save-File). Das Subsystem ist dadurch für Rebinding-Features unvollständig.

**Empfohlene Priorität:** Medium — nicht frame-kritisch, aber für jedes Spiel mit Rebinding-Support ein Pflichtfeature vor dem ersten Release.

---

## 6. SUMMARY

### Key Issues

| # | Issue | Priority |
|:-:|:------|:--------:|
| 1 | `wasActive`-Update-Reihenfolge in `EvaluateAxis` — funktioniert, ist aber fragil | 🔴 HIGH |
| 2 | `Triggered`-Event im `Held`-Branch nicht gefeuert — inkonsistentes Verhalten | 🟡 MEDIUM |
| 3 | Frame-kritische Loops über `List<T>` statt `T[]` oder `Span<T>` | 🟡 MEDIUM |
| 4 | Fehlende Deserialization-Pipeline für persistentes Rebinding | 🟡 MEDIUM (Planung) |
| 5 | Parametername `mapName` in `GetAction` ist semantisch falsch | 🟢 LOW |

### Risk Level des Subsystems

**MEDIUM** — Das Subsystem ist strukturell sauber, architektonisch korrekt geschichtet und ohne kritische Bugs. Die identifizierten Probleme sind überschaubar und keines davon ist system-breaking unter normalen Bedingungen.

### Empfohlene Reihenfolge der Fixes

1. `wasActive`-Reihenfolge in `EvaluateAxis` absichern und dokumentieren
2. `Triggered`-Verhalten für `Held` explizit definieren und implementieren
3. Frame-Loop-Datenstrukturen von `List<T>` auf `T[]` / `Span<T>` migrieren (nach Bootstrap-Phase)
4. Serialization/Deserialization Pipeline für Rebinding planen und implementieren
5. Parameternamen-Fix in `GetAction`