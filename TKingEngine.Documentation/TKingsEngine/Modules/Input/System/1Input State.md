# Subsystem: 'Input Core Pipeline'

Dieses Subsystem bildet die vollständige Datenpipeline zwischen rohen Silk.NET-Eingaben und dem engine-internen Zustandsspeicher.
Es besteht aus drei Schichten: **Converter** (Silk.NET → Engine-Enums), **IInputSink** (Empfangs-Interface für Events) und **InputState** (frame-basierter Zentralzustand aller Eingaben).

---

## Verantwortlichkeiten

- Übersetzung aller Silk.NET-Eingabe-Enums in engine-interne Enums (`KeyConverter`, `MouseConverter`, `GamepadConverter`, `GamepadAxisConverter`)
- Definition des Empfangs-Contracts für Eingabe-Events (`IInputSink`)
- Frame-basierte Zustandsverwaltung aller Eingabequellen (`InputState`)
- Bereitstellung von Current/Previous-Snapshots für Press/Release-Erkennung pro Frame
- Akkumulation von Mouse-Delta und Scroll-Delta über mehrere Events pro Frame

### Nicht-Verantwortlichkeiten

- Keine plattformspezifischen Silk.NET-Calls (liegt in `SilkNet Input Devices`)
- Keine High-Level-Abfragen wie `IsKeyPressed`, `IsKeyJustDown` (liegt im `InputManager` / `InputQuery`-Layer)
- Keine Eingabe-Bindings oder Action-Mappings
- Keine Filterung, Smoothing oder Deadzone-Verarbeitung von Analogwerten
- `GamepadAxisConverter` enthält keine Konvertierungslogik – ist eine reine Identity-Mapping-Dokumentationsschicht

---

## Inputs / Outputs

### Inputs (Converter-Schicht)

| Converter | Eingangstyp (Silk.NET) | Ausgangstyp (Engine) |
|---|---|---|
| `KeyConverter` | `Silk.NET.Input.Key` | `KeyCode?` |
| `MouseConverter` | `Silk.NET.Input.MouseButton` | `MouseButton?` |
| `GamepadConverter` | `Silk.NET.Input.ButtonName` | `GamepadButton?` |
| `GamepadAxisConverter` | — | `GamepadAxis` (Identity) |

### Inputs (IInputSink / InputState)

Alle Events werden von `IInputDevice`-Implementierungen aufgerufen:

| Methode | Daten | Quelle |
|---|---|---|
| `OnKeyDown/Up(KeyCode)` | Taste | KeyboardDevice |
| `OnMouseButtonDown/Up(MouseButton)` | Maustaste | MouseDevice |
| `OnMouseMove(Vec2D pos, Vec2D delta)` | Position + Delta | MouseDevice |
| `OnScroll(float delta)` | Scrollrad-Delta | MouseDevice |
| `OnGamepadButtonDown/Up(GamepadButton)` | Button | GamepadDevice |
| `OnGamepadAxis(GamepadAxis, float)` | Achswert (−1..1) | GamepadDevice |

### Outputs (InputState nach BeginFrame)

Der `InputState` stellt nach `BeginFrame()` konsistente Frame-Snapshots bereit:

| Feld | Typ | Beschreibung |
|---|---|---|
| `CurrentKeys` | `HashSet<KeyCode>` | Aktuell gedrückte Tasten |
| `PreviousKeys` | `HashSet<KeyCode>` | Tasten des Vorframes |
| `CurrentMouseButtons` | `HashSet<MouseButton>` | Aktuell gedrückte Maustasten |
| `PreviousMouseButtons` | `HashSet<MouseButton>` | Maustasten des Vorframes |
| `MousePosition` | `Vec2D<float>` | Aktuelle Cursorposition |
| `MouseDelta` | `Vec2D<float>` | Akkumuliertes Delta des aktuellen Frames |
| `ScrollDelta` | `float` | Akkumulierter Scroll-Wert des aktuellen Frames |
| `CurrentGamepadButtons` | `HashSet<GamepadButton>` | Aktuell gedrückte Gamepad-Buttons |
| `PreviousGamepadButtons` | `HashSet<GamepadButton>` | Gamepad-Buttons des Vorframes |
| `Axes` | `Dictionary<GamepadAxis, float>` | Letzter bekannter Achswert pro Axis |

---

## Pipeline

```
[Silk.NET Event / Poll]
        │
        ▼
[Converter]  KeyConverter / MouseConverter / GamepadConverter
        │     → gibt Engine-Enum zurück, null bei unbekanntem Input
        ▼
[IInputSink]  OnKeyDown / OnMouseMove / OnGamepadAxis / ...
        │     (implementiert durch InputState)
        ▼
[InputState]  CurrentKeys.Add / MouseDelta += delta / Axes[axis] = value
        │
        ▼
[BeginFrame]  PreviousKeys ← CurrentKeys  (Snapshot für JustPressed/JustReleased)
              MouseDelta = Vec2D.Zero      (Reset Akkumulatoren)
              ScrollDelta = 0f
        │
        ▼
[Engine Logic]  Liest CurrentKeys, PreviousKeys, MouseDelta, Axes, ...
```

### Fehlerfälle in der Pipeline
- Converter gibt `null` zurück → Event wird vom aufrufenden Device verworfen, `InputState` erhält nichts
- `OnMouseMove` wird mehrfach pro Frame aufgerufen → `MouseDelta` wird **akkumuliert** (korrekt), `MousePosition` wird überschrieben (letzter Wert gewinnt)
- `OnScroll` mehrfach pro Frame → `ScrollDelta` akkumuliert korrekt
- `BeginFrame` nicht aufgerufen → `PreviousKeys` = `CurrentKeys`, JustPressed/Released immer false

---

## Abhängigkeiten

| Abhängigkeit | Typ | Zweck |
|---|---|---|
| `TKingEngine.Abstractions.Input.Enums.*` | Engine-Abstraktion | Ziel-Enums: `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` |
| `TKingEngine.Abstractions.Input.Core.IInputSink` | Engine-Abstraktion | Interface, das `InputState` implementiert |
| `TKingEngine.Abstractions.Core.Engine.Math.Vec2D<T>` | Engine-Abstraktion | Mathematiktyp für Mausposition und -delta |
| `TKingEngine.Abstractions.Core.Engine.Logger.ILogger` | Engine-Abstraktion | Lifecycle-Logging in `InputState` |
| `Silk.NET.Input` | Externe Bibliothek | Quell-Enums in den Convertern |
| `InputManager` (extern) | Engine-Modul | Ruft `BeginFrame()`/`EndFrame()` auf `InputState` auf |
| `IInputDevice`-Implementierungen | SilkNet Input Devices | Rufen `IInputSink`-Methoden auf |

---

## Constraints

- **`BeginFrame()` exakt einmal pro Frame:** Mehrfachaufruf korrumpiert den Previous-Snapshot
- **`internal`-Felder:** `CurrentKeys`, `PreviousKeys` etc. sind `internal` — nur innerhalb des `Modules.Input`-Namespaces lesbar; kein direkter Zugriff von außen vorgesehen
- **Keine Thread-Safety:** `InputState` ist nicht thread-safe; alle Zugriffe müssen vom gleichen Thread erfolgen (üblicherweise Main/Window-Thread)
- **Converter sind zustandslos:** Alle Converter sind `static`, deterministisch und ohne Seiteneffekte — vollständig thread-safe
- **`GamepadAxisConverter` ist eine Identity-Schicht:** Enthält keine echte Konvertierungslogik; dient nur als dokumentierter Mapping-Punkt für zukünftige Divergenz zwischen Silk.NET- und Engine-Enums
- **Achswerte werden überschrieben, nicht akkumuliert:** `Axes[axis] = value` — bei mehreren Poll-Aufrufen pro Frame gewinnt immer der letzte Wert

---

## Fehlerfälle / Edge Cases

| Szenario | Verhalten |
|---|---|
| Unbekannte Taste / Button / Achse | Converter gibt `null` zurück, Device verwirft Event stillschweigend |
| `OnMouseMove` mehrfach pro Frame | `MouseDelta` akkumuliert korrekt; `MousePosition` = letzter Wert (korrekt) |
| `BeginFrame` nicht aufgerufen | Previous-Snapshot nicht aktualisiert → JustPressed/Released-Logik im höheren Layer defekt |
| `EndFrame` tut derzeit nichts | Reserviert; kein aktueller Effekt, muss aber im Lifecycle korrekt platziert bleiben |
| Key bleibt über mehrere Frames gedrückt | `CurrentKeys.Add` ist idempotent (HashSet); kein Duplikat-Problem |
| Gamepad-Achse ohne vorherige Initialisierung abgefragt | `Axes`-Dictionary gibt `KeyNotFoundException` wenn direkt indexiert — abhängig vom Query-Layer |
| `ScrollDelta` bei mehreren Scroll-Events | Akkumuliert korrekt via `+=` |

---

## Offene Punkte / TODOs

- **`GamepadAxisConverter` ist redundant:** Enthält keine Logik; entweder entfernen oder mit echter Mapping-Logik für Divergenzfälle befüllen
- **`Axes`-Dictionary ohne Default:** Direkter Index-Zugriff wirft Exception bei unbekannter Axis — `TryGetValue` oder Default-Initialisierung fehlt im Query-Layer
- **`EndFrame` ist leer:** Geplante Hooks für Input-Smoothing, Filtering oder Post-Frame-Validierung fehlen noch
- **`TriggerValues`-Dictionary:** Deklariert in `InputState`, aber nirgendwo befüllt (`OnGamepadAxis` schreibt in `Axes`, nicht in `TriggerValues`) — toter Code oder unfertige Feature-Trennung
- **Thread-Safety:** Bei zukünftiger asynchroner Input-Verarbeitung (z.B. separater Input-Thread) wäre ein `lock` oder `ConcurrentDictionary` nötig