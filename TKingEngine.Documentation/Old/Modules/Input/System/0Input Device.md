# Subsystem: 'SilkNet Input Devices'

Plattformspezifische Implementierung der Engine-Input-Abstraktion auf Basis von Silk.NET.
Das Subsystem stellt drei konkrete Eingabegeräte bereit (`KeyboardDevice`, `MouseDevice`, `GamepadDevice`), die alle über `IInputDevice` abstrahiert und durch die `SilkNetInputFactory` erstellt werden.

---

## Verantwortlichkeiten

- Übersetzung von rohen `Silk.NET`-Eingabeereignissen in engine-interne Events via `IInputSink`
- Lifecycle-Verwaltung aller Eingabegeräte (Initialize → RegisterEvents → Poll → Dispose)
- Event-basierte Verarbeitung von Tastatur-, Maus- und Gamepad-Eingaben
- Polling-basierte Verarbeitung analoger Gamepad-Inputs (Sticks, Trigger)
- Delta-Berechnung für Mausbewegungen inkl. Spike-Prävention nach Cursor-Moduswechsel
- Konvertierung von Analog-Trigger-Werten in digitale Button-Events (Threshold-Logik)
- Cursor-Modus-Steuerung (Visible, Hidden, Locked, Confined)

### Nicht-Verantwortlichkeiten

- Keine Verarbeitung von Eingaben auf Engine-Logik-Ebene (kein Binding, kein Action-Mapping)
- Keine Verwaltung mehrerer gleichzeitig angeschlossener Geräte desselben Typs (immer Index `[0]`)
- Keine Persistenz oder Serialisierung von Eingabezuständen
- Kein Rumble / Force-Feedback
- Kein Hot-Plug-Handling (Geräte werden nur bei Initialisierung erkannt)

---

## Inputs / Outputs

### Inputs

| Quelle | Typ | Beschreibung |
|---|---|---|
| `IInputContext` (Silk.NET) | Plattform-API | Liefert rohe Gerätereferenzen bei Konstruktion |
| `IGamepad.ButtonDown/Up` | Event | Digitale Gamepad-Buttons |
| `IGamepad.Thumbsticks` | Poll | Analoge Stick-Werte (X/Y pro Stick) |
| `IGamepad.Triggers` | Poll | Analoge Trigger-Werte (0.0–1.0) |
| `IKeyboard.KeyDown/Up` | Event | Tastaturereignisse mit Scancode |
| `IMouse.MouseMove` | Event | Absolute Cursorposition als `Vector2` |
| `IMouse.MouseDown/Up` | Event | Maustastenereignisse |
| `IMouse.Scroll` | Event | Scrollrad-Delta (`ScrollWheel.Y`) |
| `EngineCursorMode` | Methode | Cursor-Modus-Anforderung von außen |

### Outputs

Alle Outputs werden über `IInputSink` an den Engine-Input-Pipeline weitergegeben:

| Methode | Auslöser | Gerät |
|---|---|---|
| `OnKeyDown(KeyCode)` | `KeyDown`-Event | Keyboard |
| `OnKeyUp(KeyCode)` | `KeyUp`-Event | Keyboard |
| `OnMouseButtonDown(MouseButton)` | `MouseDown`-Event | Mouse |
| `OnMouseButtonUp(MouseButton)` | `MouseUp`-Event | Mouse |
| `OnMouseMove(Vec2D pos, Vec2D delta)` | `MouseMove`-Event | Mouse |
| `OnScroll(float y)` | `Scroll`-Event | Mouse |
| `OnGamepadButtonDown(GamepadButton)` | Event + Threshold | Gamepad |
| `OnGamepadButtonUp(GamepadButton)` | Event + Threshold | Gamepad |
| `OnGamepadAxis(GamepadAxis, float)` | Poll | Gamepad |

---

## Pipeline

### Keyboard
1. `KeyDown`/`KeyUp`-Event von Silk.NET empfangen
2. `KeyConverter.Convert(Key)` → `KeyCode?`
3. Bei gültigem Wert: `sink.OnKeyDown/OnKeyUp(keyCode)` aufrufen

### Mouse
1. Ereignis von Silk.NET empfangen (`MouseMove`, `MouseDown/Up`, `Scroll`)
2. **MouseMove:** Delta = `current - lastPosition`; bei aktivem `skipNextDelta`-Flag: Delta = `(0,0)`, Flag zurücksetzen
3. `MouseConverter.Convert(MouseButton)` → `MouseButton?`
4. Konvertierte Werte an `IInputSink` weiterleiten

### Gamepad
1. **Event-Pfad:** `ButtonDown`/`ButtonUp` → `GamepadConverter.Convert(Button.Name)` → `sink.OnGamepadButtonDown/Up`
2. **Poll-Pfad (pro Frame):**
   - Thumbsticks[0/1] → `OnGamepadAxis` (LeftStickX/Y, RightStickX/Y)
   - Triggers[0/1] → `OnGamepadAxis` (LeftTrigger, RightTrigger)
   - `HandleTriggerButton`: `value >= TriggerThreshold` → `OnGamepadButtonDown`, sonst `OnGamepadButtonUp`

### Fehlerfälle
- Gerät nicht verbunden (`null`): Alle Methoden brechen frühzeitig ab (Guard-Clause), kein Crash
- `sink` ist `null` bei Events: Null-Conditional Operator (`sink?.OnXxx`) verhindert NPE
- Converter liefert `null`: Events werden stillschweigend verworfen (`if (!keyCode.HasValue) return`)

---

## Abhängigkeiten

| Abhängigkeit | Typ | Zweck |
|---|---|---|
| `Silk.NET.Input` | Externe Bibliothek | Plattform-Input-API (IKeyboard, IMouse, IGamepad) |
| `TKingEngine.Abstractions.Input.Core.IInputSink` | Engine-Abstraktion | Ziel für alle weitergeleiteten Eingabe-Events |
| `TKingEngine.Abstractions.Input.Devices.IInputDevice` | Engine-Abstraktion | Gemeinsames Interface aller Eingabegeräte |
| `TKingEngine.Abstractions.Core.Engine.Logger.ILogger` | Engine-Abstraktion | Logging von Lifecycle-Ereignissen |
| `KeyConverter` | Interner Converter | Silk.NET `Key` → Engine `KeyCode` |
| `MouseConverter` | Interner Converter | Silk.NET `MouseButton` → Engine `MouseButton` |
| `GamepadConverter` | Interner Converter | Silk.NET `ButtonName` → Engine `GamepadButton` |
| `SilkNetInputFactory` | Interner Factory | Erstellt alle drei Geräte aus `IInputContext` |

---

## Constraints

- **Gerät-Index fix auf `[0]`:** Immer nur das erste erkannte Gerät wird verwendet; Multi-Device nicht unterstützt
- **Gamepad ist optional:** `IsConnected = false` ist ein gültiger Zustand, kein Fehler
- **Trigger-Threshold:** Fester Default von `0.5f`; öffentlich konfigurierbar, aber nicht persistiert
- **`Poll()` nur für Gamepad relevant:** Keyboard und Mouse sind rein event-getrieben; ihre `Poll()`-Methode ist leer
- **Threading:** Silk.NET-Events laufen im Window-Thread; keine Thread-Safety-Mechanismen vorhanden

---

## Fehlerfälle / Edge Cases

| Szenario | Verhalten |
|---|---|
| Kein Gamepad angeschlossen | `IsConnected = false`, Initialisierung loggt Info, alle Methoden werden übersprungen |
| Keine Tastatur / Maus erkannt | `logger.Warn`, kein Absturz |
| Cursor-Moduswechsel (z.B. auf `Locked`) | `skipNextDelta = true` → nächstes `OnMouseMove` sendet Delta `(0,0)`, verhindert Input-Spike |
| Silk.NET liefert unbekannte `ButtonName` | `GamepadConverter` gibt `null` zurück, Event wird verworfen |
| `RegisterEvents` vor `Initialize` aufgerufen | Funktioniert, aber Position-Sync für Mouse fehlt → potenziell falsches erstes Delta |
| `Dispose` ohne vorheriges `RegisterEvents` | `UnregisterEvents` prüft auf `null`, kein Fehler |
| Weniger als 2 Thumbsticks / Triggers | `Count >= 2`-Check verhindert Index-Out-of-Range |

---

## Offene Punkte / TODOs

- **Multi-Device-Support:** Nur `[0]` wird genutzt; mehrere Gamepads / Tastaturen nicht unterstützt
- **Hot-Plug:** Neu angeschlossene Geräte nach Initialisierung werden nicht erkannt
- **`ConfinedHidden` Cursor-Modus:** Wird auf `SilkCursorMode.Hidden` gemappt, ohne tatsächliche Einschränkung des Cursors auf das Fenster
- **Trigger-Flanken-Erkennung im Poll:** `HandleTriggerButton` wird jeden Frame aufgerufen → `OnGamepadButtonDown` feuert kontinuierlich, solange Threshold überschritten (kein "nur bei Statuswechsel")
- **`sink` in `Poll` vs. `RegisterEvents`:** `GamepadDevice.Poll` bekommt `sink` als Parameter, speichert ihn aber nicht; `OnButtonDown/Up` nutzt das gespeicherte `this.sink` → Inkonsistenz bei unterschiedlichen Sink-Instanzen