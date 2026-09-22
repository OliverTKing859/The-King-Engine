# Configuration Phase 8 - Runtime Settings

## Analyseergebnis

Der aktuelle direkte Runtime-Use-Case ist:

```text
CyAGame
  ↓
IGameContext.Settings.UpdateWindow(...)
  ↓
RuntimeSettingsFacade
  ↓
WindowModule
  ↓
WindowTransition.Execute
  ↓
Window backend
```

Im aktuellen Game wird tatsächlich nur `WindowMode` zur Runtime geändert. Die
Änderung wird durch `F11` in `CyAGame` ausgelöst.

Aktuell gibt es keinen direkten Runtime-Consumer für:

- `GraphicsSettings.VSync`
- Window Width
- Window Height
- Window Resizable
- Window Title
- Input-Settings
- Camera-Settings über eine Engine-Runtime-API

## Implementierter Minimalpfad

Der direkte Game-Runtime-Pfad wurde auf den tatsächlich vorhandenen Owner-
Mechanismus ausgerichtet.

```text
WindowMode change
      ↓
WindowModule.RequestMode
      ↓
WindowInstance.Transition.Execute
      ↓
WindowTransition
      ↓
IWindowTransitionDriver
```

`WindowTransition` besitzt bereits die notwendige technische Verantwortung:

- Erkennen eines No-op
- Auflösen des Zielmodus
- Sichern des Windowed-Baselines
- Zurücksetzen des aktuellen Modus
- Anwenden des Zielmodus
- Aktualisieren des Window-Runtime-States
- Wiederherstellen des vorherigen Zustands bei Fehlern

Die Window-Transition ist damit der tatsächliche Apply-Owner. Das Configuration-
oder Root-System implementiert keine Window-Mode-Technik.

### No-op

```text
Windowed → Windowed
```

liefert keinen Apply-Vorgang und verändert den Runtime-State nicht.

### Erfolgreicher Apply

Bei einem tatsächlichen Moduswechsel:

```text
Windowed → BorderlessWindowed
```

wird der native Transition-Driver ausgeführt und der Window-Runtime-State erst
nach erfolgreichem Apply aktualisiert.

### Fehler

Fehler während der Transition lösen weiterhin die vorhandene Restore-Logik des
Window-Owners aus. Die Runtime-Facade committed den neuen Configuration-State
nicht, wenn der Window-Owner den Apply-Vorgang nicht erfolgreich beendet.

## RuntimeSettingsFacade

`RuntimeSettingsFacade` bleibt als bestehender öffentlicher Game-Zugang erhalten,
ist für direkte Runtime-Änderungen jedoch bewusst reduziert:

### Unterstützt

```text
WindowSettingsChange.Mode
```

### Derzeit nicht unterstützt

```text
Width
Height
Resizable
Title
```

Diese Werte werden nicht stillschweigend als angewendet markiert. Die API liefert
`Unhandled`, weil der aktuelle Runtime-Owner keine direkte Apply-Funktion dafür
bereitstellt.

### Persistence

Eine erfolgreiche Runtime-Änderung markiert den Persistence-State als `Dirty`,
schreibt aber nicht automatisch in eine Datei.

Persistence bleibt ein expliziter separater Vorgang über:

```text
IRuntimeSettings.Persist()
```

Damit ist die Runtime-Änderung von der späteren Persistence getrennt.

## Runtime-State

Der bestehende `RuntimeSettingsSnapshot` bleibt vorläufig erhalten, weil der
aktuelle File-Reload-Pfad ihn weiterhin benötigt. Für den direkten Game-Apply-
Pfad ist kein vollständiger Snapshot-Diff erforderlich.

Der direkte Pfad verwendet nur:

```text
aktueller Window-Modus
→ Owner Apply
→ bei Erfolg State Commit
```

Die alte Snapshot-/Diff-Struktur ist damit kein notwendiger Bestandteil des
direkten UI-Runtime-Changes, bleibt aber für den noch nicht migrierten externen
Reload-Pfad bestehen.

## Runtime-Settings-Tabelle

| Setting | Modul | Startup Source | Runtime veränderbar | Apply | Recreate | Aktueller Befund |
|---|---|---|---|---|---|---|
| `Window.Title` | Window | Engine/Game möglich | Nein im aktuellen API-Pfad | Nicht implementiert | Nein | Startup-only im bestehenden Window-Owner |
| `Window.Width` | Window | `Options/settings/Engine.toml` | Nicht aktuell | Nicht implementiert | Unklar | Legacy-Policy behauptet HotReload, Owner kann es nicht anwenden |
| `Window.Height` | Window | `Options/settings/Engine.toml` | Nicht aktuell | Nicht implementiert | Unklar | wie Width |
| `Window.Resizable` | Window | `Options/settings/Engine.toml` | Nicht aktuell | Nicht implementiert | Unklar | native Unterstützung existiert, Runtime-Grenze fehlt |
| `Window.Mode` | Window | `Options/settings/Engine.toml` | Ja | `WindowTransition` | Nein im aktuellen Pfad | tatsächlich von CyAGame verwendet |
| `Graphics.VSync` | Graphics | `Options/settings/Engine.toml` | Kein direkter Consumer | Nicht implementiert | Policy: Restart | kein Runtime-Apply-Owner vorhanden |
| `Input.EnableKeyboard` | Input | `Options/config/Engine.toml` | Nein | Startup | Startup only | steuert Device-Erzeugung |
| `Input.EnableMouse` | Input | `Options/config/Engine.toml` | Nein | Startup | Startup only | steuert Device-Erzeugung |
| `Input.EnableGamepad` | Input | `Options/config/Engine.toml` | Nein | Startup | Startup only | steuert Device-Erzeugung |
| `Camera.InvertX` | Game aktuell | `Options/settings/Game.toml` | Game-intern | Game | Nein | nur `CyAGame` verwendet den Wert |
| `Camera.InvertY` | Game aktuell | `Options/settings/Game.toml` | Game-intern | Game | Nein | Camera-Ownership bleibt offen |
| `Camera.Sensitivity` | Game aktuell | `Options/settings/Game.toml` | Game-intern | Game | Nein | kein Engine-Camera-Consumer |

## Bewertung der alten Komponenten

| Alter Bestandteil | Entscheidung | Begründung |
|---|---|---|
| `SettingsChange` | KEEP vorläufig | wird vom externen Reload-Pfad verwendet |
| `SettingsDiff` | DEFER / SIMPLIFY später | für direkten UI-Mode-Change nicht erforderlich, für File Reload noch verwendet |
| `RuntimeSettingsDiffCalculator` | DEFER | ausschließlich im alten File-Reload-Pfad verwendet |
| `RuntimeSettingsSnapshot` | KEEP vorläufig | wird von Reload und Persistence-Bridge verwendet |
| `RuntimeSettingsState` | KEEP vorläufig | Legacy-Basiszustand für Engine-Settings und Writer |
| `SettingsReloadPolicy` | DEFER TO PHASE 9 | Reload-/Policy-Thema, nicht direkter Runtime-Change |
| `SettingsReloadPolicyResolver` | DEFER TO PHASE 9 | kennt nur den alten Pfad und String-Setting-Paths |
| `SettingsApplyResult` | DEFER | alter Reload-/Router-Vertrag |
| `SettingsApplyStatus` | DEFER | alter Reload-/Router-Vertrag |
| `SettingsFailure` / Failure-Stufen | DEFER | Reload-Fehlerklassifikation |
| `SettingsRecreateRequest` | DEFER | keine aktive direkte Recreation-Anforderung |
| `SettingsRecreateRouter` | DEFER / REMOVE prüfen | keine konkrete Handler-Registrierung im direkten Pfad |
| `RuntimeSettingsApplyRouter` | DEFER TO PHASE 9 | bleibt aktuell nur für externen File Reload |
| `SettingsReloadCoordinator` | DEFER TO PHASE 9 | File Watching und Reload, nicht Runtime API |
| `ReloadExternalSettingsReloadPipeline` | DEFER TO PHASE 9 | ausschließlich File Reload |
| `RuntimePersistenceState` | DEFER | Persistence bleibt separat |
| `SettingsWriteOriginTracker` | DEFER TO PHASE 9 | verhindert File-Watcher-Echos |
| `RuntimeSettingsFacade` | KEEP / SIMPLIFY | öffentliche Runtime-Grenze; direkter Mode-Apply-Pfad |

## Apply vs Recreate

### WindowMode

Der bestehende Window-Code führt eine direkte, reversible Transition aus. Ein
separater globaler Recreate-Router ist für den aktuellen direkten Use-Case nicht
erforderlich.

### Width / Height / Resizable

Diese Werte werden beim Window-Aufbau verwendet. Der aktuelle Window-Owner besitzt
keine getestete öffentliche Runtime-Änderung für sie. Sie werden daher nicht als
erfolgreich angewendet gemeldet. Ob später Apply oder Recreate erforderlich ist,
bleibt offen.

### VSync

Der aktuelle Code besitzt keinen direkten Graphics-Runtime-Apply-Owner. Der alte
Policy-Resolver ordnet VSync `RequiresRestart` zu. Ein neuer Apply- oder Recreate-
Pfad wurde nicht erfunden.

## Fehler- und State-Konsistenz

Die Runtime-Facade committet den Window-Mode erst nach erfolgreichem
`WindowTransition.Execute`.

```text
Apply fehlgeschlagen
→ Snapshot bleibt unverändert
→ Runtime State behauptet keinen nicht angewendeten Wert
```

Ein erfolgreicher Runtime-Apply setzt Persistence lediglich auf `Dirty`. Das
Schreiben bleibt explizit und getrennt.

## Nicht Bestandteil dieser Phase

- File Reload
- Hot Reload
- `SettingsWatcher`
- `SettingsReloadCoordinator`
- Runtime-Diff für UI-Änderungen
- automatische Persistence
- Graphics-VSync-Apply
- Window-Resize-Apply
- globaler Recreate-Mechanismus
- Camera-Ownership-Migration
- generische Reflection-basierte Settings-Suche

## Tests

Die Window-Runtime-Tests prüfen:

- No-op bei unverändertem Modus
- tatsächlichen Apply durch `WindowTransition`
- Aktualisierung des Owner-Runtime-States

## Schlussfolgerung

Der kleinste tatsächlich benötigte direkte Runtime-Pfad ist derzeit:

```text
Game UI
  ↓
IRuntimeSettings.UpdateWindow(Mode)
  ↓
RuntimeSettingsFacade
  ↓
WindowModule
  ↓
WindowTransition
  ↓
Window backend
```

Die vielen alten Snapshot-, Diff-, Policy-, Coordinator-, Router- und
Persistence-Abstraktionen werden nicht als Voraussetzung für diesen Pfad
beibehalten. Sie bleiben nur dort bestehen, wo der noch nicht migrierte externe
File-Reload-Pfad sie tatsächlich verwendet.
