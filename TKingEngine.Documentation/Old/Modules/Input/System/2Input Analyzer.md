# Subsystem: 'InputAnalyzer'

High-Level-Auswertungsschicht über `InputState`, die rohe Frame-Snapshots in semantische Eingabe-Queries übersetzt.
Liefert typisierte Abfragen für alle drei Gerätetypen: Down/Pressed/Released, Hold-Zeiten, Double-Press, Long-Press und geräteübergreifende Kombos via `InputChord`.

---

## Verantwortlichkeiten

- Bereitstellung von `IsDown`, `IsPressed`, `IsReleased` für Keyboard, Mouse und Gamepad
- Hold-Zeit-Akkumulation pro Button/Taste und Auswertung via `IsKeyLongPressed`, `GetKeyHoldTime` etc.
- Double-Press-Erkennung mit konfigurierbarem Zeitfenster (`InputConstants.DoublePressTime`)
- Long-Press-Erkennung mit konfigurierbarem Schwellwert (`InputConstants.LongPressThreshold`)
- Geräteübergreifende Kombos via `InputChord` / `InputToken` (`IsComboPressed`, `IsComboHeld`)
- Convenience-Methoden für Keyboard-Combos (`IsKeyComboPressed`) und Mouse+Keyboard-Combos (`IsMouseComboPressed`)
- Deadzone-Verarbeitung für Gamepad-Achsen (`GetAxis`, `GetLeftStick`, `GetRightStick`)

### Nicht-Verantwortlichkeiten

- Kein Empfang oder Speichern von Roh-Events (liest nur aus `InputState`)
- Kein Action-Binding oder Input-Mapping (kein "Jump = Space" o.ä.)
- Kein Verwalten von `InputState`-Lifecycle (`BeginFrame`/`EndFrame`)
- Keine Analog-Smoothing oder Filterkurven (nur einfache Deadzone)
- Keine Erkennung von Eingabe-Sequenzen über mehrere Frames (nur Einzel-Frames und Zeitstempel)
- Keine Unterscheidung von linkem / rechtem Modifier als Combo-Modifier (nur Token-basiert)

---

## Inputs / Outputs

### Inputs

| Quelle | Typ | Beschreibung |
|---|---|---|
| `InputState.CurrentKeys` | `HashSet<KeyCode>` | Aktuell gedrückte Tasten |
| `InputState.PreviousKeys` | `HashSet<KeyCode>` | Tasten des Vorframes |
| `InputState.CurrentMouseButtons` | `HashSet<MouseButton>` | Aktuell gedrückte Maustasten |
| `InputState.PreviousMouseButtons` | `HashSet<MouseButton>` | Maustasten des Vorframes |
| `InputState.CurrentGamepadButtons` | `HashSet<GamepadButton>` | Aktuell gedrückte Gamepad-Buttons |
| `InputState.PreviousGamepadButtons` | `HashSet<GamepadButton>` | Gamepad-Buttons des Vorframes |
| `InputState.MousePosition` | `Vec2D<float>` | Aktuelle Cursorposition |
| `InputState.MouseDelta` | `Vec2D<float>` | Bewegungs-Delta des Frames |
| `InputState.ScrollDelta` | `float` | Scroll-Delta des Frames |
| `InputState.Axes` | `Dictionary<GamepadAxis, float>` | Achswerte (−1..1) |
| `delta` (Update) | `float` | Frame-Deltazeit für Hold-Akkumulation |
| `elapsed` (Double-Press) | `float` | Absolute Engine-Zeit für Zeitfenster-Vergleich |

### Outputs

Alle Outputs sind reine Query-Rückgaben (kein State verändert sich von außen):

| Methode | Rückgabe | Beschreibung |
|---|---|---|
| `IsKeyDown/Pressed/Released(KeyCode)` | `bool` | Tastaturzustand im aktuellen Frame |
| `IsKeyLongPressed(KeyCode)` | `bool` | Taste seit ≥ `LongPressThreshold` gehalten |
| `IsKeyDoublePressed(KeyCode, float)` | `bool` | Zwei Presses innerhalb `DoublePressTime` |
| `GetKeyHoldTime(KeyCode)` | `float` | Gehaltene Zeit in Sekunden |
| `IsMouseDown/Pressed/Released(MouseButton)` | `bool` | Mausbutton-Zustand im aktuellen Frame |
| `IsMouseLongPressed(MouseButton)` | `bool` | Button seit ≥ `LongPressThreshold` gehalten |
| `IsMouseDoublePressed(MouseButton, float)` | `bool` | Zwei Presses innerhalb `DoublePressTime` |
| `GetMouseHoldTime(MouseButton)` | `float` | Gehaltene Zeit in Sekunden |
| `GetMousePosition/Delta()` | `Vec2D<float>` | Direktdurchleitung aus `InputState` |
| `GetScrollDelta()` | `float` | Direktdurchleitung aus `InputState` |
| `IsGamepadDown/Pressed/Released(GamepadButton)` | `bool` | Gamepad-Button-Zustand im aktuellen Frame |
| `IsGamepadLongPressed(GamepadButton)` | `bool` | Button seit ≥ `LongPressThreshold` gehalten |
| `IsGamepadDoublePressed(GamepadButton, float)` | `bool` | Zwei Presses innerhalb `DoublePressTime` |
| `GetGamepadHoldTime(GamepadButton)` | `float` | Gehaltene Zeit in Sekunden |
| `GetAxis(GamepadAxis, float deadzone)` | `float` | Achswert mit Deadzone; 0f wenn im Deadzone-Bereich |
| `GetLeftStick/GetRightStick(float deadzone)` | `Vec2D<float>` | Stick-Position mit Deadzone pro Achse |
| `IsComboPressed/Held(InputChord)` | `bool` | Geräteübergreifende Kombo-Abfrage |
| `IsKeyComboPressed/Held(KeyCode, ...)` | `bool` | Keyboard-Kombo-Convenience |
| `IsMouseComboPressed/Held(MouseButton, ...)` | `bool` | Mouse+Keyboard-Kombo-Convenience |
| `IsGamepadComboPressed/Held(GamepadButton, ...)` | `bool` | Gamepad-Kombo-Convenience |

---

## Pipeline

### Update (einmal pro Frame)
```
InputManager ruft Update(delta, currentTime) auf
  └─ UpdateHold(CurrentKeys,           keyHoldTimes,          delta)
  └─ UpdateHold(CurrentMouseButtons,   mouseButtonHoldTimes,  delta)
  └─ UpdateHold(CurrentGamepadButtons, gamepadButtonHoldTimes, delta)

UpdateHold<T>:
  foreach pressed   → hold[key] += delta      (Add oder Akkumulieren)
  foreach released  → hold.Remove(key)        (Einträge nur bei gedrückten Keys)
```

### IsPressed (JustDown-Logik)
```
Current.Contains(key) && !Previous.Contains(key)
```

### IsReleased (JustUp-Logik)
```
!Current.Contains(key) && Previous.Contains(key)
```

### IsDoublePressed
```
1. IsPressed(key)?           → nein: return false
2. lastPressTime[key] vorhanden && (elapsed - last) ≤ DoublePressTime?
3. lastPressTime[key] = elapsed  (immer aktualisieren, auch beim ersten Press)
4. return Ergebnis aus Schritt 2
```

### IsComboPressed
```
1. IsPressed(chord.Main)?       → nein: return false
2. Alle chord.Modifiers: IsDown(modifier)?  → false wenn einer fehlt
3. return true
```

### Fehlerfälle
- `Update` nicht aufgerufen → `keyHoldTimes` veraltet, Hold/LongPress-Abfragen liefern falsche Werte
- `elapsed` nicht monoton → Double-Press kann fälschlich feuern oder niemals feuern
- `InputChord` mit leerem Modifiers-Array → `chord.Modifiers.All(...)` ist immer `true` → Combo = nur Main

---

## Abhängigkeiten

| Abhängigkeit | Typ | Zweck |
|---|---|---|
| `InputState` | Internes Modul | Einzige Datenquelle; alle Abfragen lesen daraus |
| `InputChord` / `InputToken` | Abstraktion | Datenstruktur für geräteübergreifende Kombos |
| `InputDeviceType` | Abstraktion | Enum zur Token-Dispatch-Logik in `IsDown`/`IsPressed` |
| `InputConstants` | Internes Modul | `LongPressThreshold`, `DoublePressTime`, `DefaultDeadzone` |
| `Vec2D<float>` | Engine-Math | Rückgabetyp für Maus- und Stick-Positionen |
| `ILogger` | Engine-Abstraktion | Lifecycle-Logging bei Initialisierung |
| `InputManager` (extern) | Engine-Modul | Ruft `Update()` auf; koordiniert Lifecycle |

---

## Constraints

- **`Update()` exakt einmal pro Frame:** Mehrfachaufruf akkumuliert Hold-Zeiten zu schnell; kein Aufruf lässt Hold-Tracking einfrieren
- **`elapsed` muss monoton steigen:** Double-Press-Logik basiert auf Zeitdifferenz; nicht-monotone Werte produzieren falsches Verhalten
- **Kein eigener Frame-Snapshot:** `InputAnalyzer` besitzt keinen eigenen Current/Previous-State; er ist vollständig von `InputState.BeginFrame()` abhängig
- **Deadzone per Achse, nicht radial:** `GetLeftStick` wendet Deadzone auf X und Y einzeln an — keine kreisförmige Deadzone; Stick-Diagonalen verhalten sich anders als bei radialer Deadzone
- **`InputChord`-Modifier sind reine IsDown-Checks:** Modifier müssen gehalten sein, aber nicht just-pressed sein — kein Reihenfolge-Enforcement

---

## Fehlerfälle / Edge Cases

| Szenario | Verhalten |
|---|---|
| `Update()` nicht aufgerufen | Hold-Zeiten eingefroren; `IsKeyLongPressed` liefert stale Ergebnis |
| `IsKeyDoublePressed` beim allerersten Press | `lastPressTime` leer → `isDouble = false`; `lastPressTime[key]` wird gesetzt — korrekt |
| `IsKeyDoublePressed` zwei identische `elapsed`-Werte | `elapsed - last = 0 ≤ DoublePressTime` → gilt als Double-Press — ggf. unerwünscht bei fixed timestep |
| Combo mit nur Main, keine Modifier | `All()` auf leerem Array = `true` → `IsComboPressed = IsPressed(Main)` — konsistentes Verhalten |
| `GetAxis` mit nicht vorhandener Axis | `TryGetValue` gibt `0f` zurück — sicher, kein Exception |
| `InputToken.Code` nicht zum Enum passend | Direkter Cast `(KeyCode)token.Code` — kein Bounds-Check; bei ungültigem Wert undefiniertes Verhalten |
| Hold-Tracking bei sehr vielen gleichzeitig gehaltenen Keys | `UpdateHold` iteriert über alle `current` + alle `hold`-Keys — O(n) pro Frame, unkritisch bei typischen Eingaben |

---

## Offene Punkte / TODOs

- **Radiale Deadzone fehlt:** `GetLeftStick`/`GetRightStick` wenden Deadzone pro Achse an, nicht auf den Stick-Vektor als Ganzes — führt zu "quadratischer" Deadzone statt kreisförmiger
- **`IsComboPressed` für gemischte Geräte:** Ein `InputChord` mit Modifier aus verschiedenen Geräten (z.B. Keyboard + Gamepad) ist möglich, aber nicht explizit dokumentiert oder getestet
- **`currentTime`-Parameter in `Update` wird nicht genutzt:** Signatur nimmt `currentTime` entgegen, aber die Methode verwendet ihn nicht — entweder entfernen oder für zukünftige Zeitstempel-Features reservieren
- **Kein Repeat-Rate-Support:** Kein `IsKeyRepeating`-Mechanismus (Tastatur-Wiederholung nach gehaltenem Key wie in UI-Contexts)
- **Double-Press bei `elapsed = 0` (Fixed Timestep):** Zwei aufeinanderfolgende Presses im selben Frame-Tick würden als Double-Press gewertet
- **`InputToken`-Cast ist unsicher:** `(KeyCode)token.Code` ohne Validierung — ein Enum-Bounds-Check oder ein `TryConvert`-Muster wäre robuster