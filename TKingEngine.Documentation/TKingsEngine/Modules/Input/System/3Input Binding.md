# Subsystem: 'Input Binding System'

Abstraktion zwischen rohen Eingabe-Queries (`InputAnalyzer`) und gameplay-seitiger Verwendung.
Das System definiert einen einheitlichen Evaluierungs-Contract (`InputBinding`) und stellt fünf konkrete Implementierungen bereit: `KeyBinding`, `MouseButtonBinding`, `GamepadButtonBinding`, `GamepadAxisBinding` sowie die abstrakte Basis selbst.

---

## Verantwortlichkeiten

- Definition eines einheitlichen Contracts für geräteunabhängige Eingabe-Auswertung (`InputBinding.IsPressed`, `IsHeld`, `IsReleased`, `GetAxis`)
- Kapselung von Primary-Button + optionalen Modifier-Buttons für Keyboard, Mouse und Gamepad
- Analog-Achsen-Binding mit konfigurierbarer Deadzone (`GamepadAxisBinding`)
- Serialisierung aller Bindings in persistente String-Repräsentationen für Rebinding und Debugging
- Bereitstellung eines Default-`GetAxis`-Rückgabewerts (`0f`) für nicht-analoge Bindings

### Nicht-Verantwortlichkeiten

- Kein Speichern oder Verwalten von Bindings (keine Registry, keine Map — liegt im `InputManager`/`ActionMap`)
- Kein Deserialisieren von Binding-Strings (nur `Serialize`, kein `Deserialize`)
- Keine Timing-Logik (Hold-Zeit, Double-Press, Long-Press — liegt im `InputAnalyzer`)
- Keine geräteübergreifenden Modifier (z.B. Keyboard-Modifier für Gamepad-Button nicht vorgesehen)
- Kein Rebinding zur Laufzeit (Bindings sind nach Konstruktion immutable)
- `GamepadAxisBinding.IsPressed` unterscheidet nicht zwischen "gerade über Schwelle getreten" und "schon länger über Schwelle" (kein echter Rising-Edge für Achsen)

---

## Inputs / Outputs

### Inputs

| Klasse | Konstruktor-Parameter | Beschreibung |
|---|---|---|
| `KeyBinding` | `KeyCode key, params KeyCode[] modifiers` | Haupttaste + optionale Modifier |
| `MouseButtonBinding` | `MouseButton button, params MouseButton[] modifiers` | Haupttaste + optionale Modifier (alle Mouse) |
| `GamepadButtonBinding` | `GamepadButton button, params GamepadButton[] modifiers` | Haupttaste + optionale Modifier (alle Gamepad) |
| `GamepadAxisBinding` | `GamepadAxis axis`, `Deadzone` (init) | Ziel-Achse + Deadzone-Schwelle |
| Alle Eval-Methoden | `InputAnalyzer analyzer` | Aktueller Frame-Zustand |

### Outputs

| Methode | Rückgabe | Beschreibung |
|---|---|---|
| `IsPressed(analyzer)` | `bool` | Taste/Button im aktuellen Frame aktiviert (Rising Edge) |
| `IsHeld(analyzer)` | `bool` | Taste/Button aktuell gehalten |
| `IsReleased(analyzer)` | `bool` | Taste/Button im aktuellen Frame losgelassen (Falling Edge) |
| `GetAxis(analyzer)` | `float` | Analogwert (−1..1); `0f` für nicht-analoge Bindings |
| `Serialize()` | `string` | Persistente String-Repräsentation |

**Serialisierungs-Format:**

| Binding | Beispiel-Output |
|---|---|
| `KeyBinding(W, LeftShift)` | `Key:LeftShift+W` |
| `MouseButtonBinding(Left)` | `Mouse:Left` |
| `GamepadButtonBinding(A, RightBumper)` | `Gamepad:RightBumper+A` |
| `GamepadAxisBinding(LeftStickX)` | `Axis:LeftStickX` |

---

## Pipeline

### Button-Evaluation (KeyBinding / MouseButtonBinding / GamepadButtonBinding)

```
IsPressed(analyzer):
  analyzer.IsPressed(MainToken())   ← Current ∩ !Previous
  && ModifiersDown(analyzer)        ← alle Modifier in Current

IsHeld(analyzer):
  analyzer.IsDown(MainToken())      ← Current enthält Button
  && ModifiersDown(analyzer)

IsReleased(analyzer):
  analyzer.IsReleased(MainToken())  ← !Current ∩ Previous   [ABER: FEHLER – siehe Offene Punkte]
  && ModifiersDown(analyzer)
```

### Axis-Evaluation (GamepadAxisBinding)

```
GetAxis(analyzer):
  analyzer.GetAxis(Axis, Deadzone)  ← 0f wenn |value| < Deadzone

IsPressed(analyzer):
  |GetAxis| > Deadzone              ← kein echter Rising-Edge

IsHeld(analyzer):
  |GetAxis| > Deadzone              ← identisch mit IsPressed

IsReleased(analyzer):
  |GetAxis| <= Deadzone             ← Achse im Deadzone-Bereich
```

### Fehlerfälle
- `ModifiersDown` mit leerem Array → `All()` = `true` → nur Main entscheidend (korrekt)
- `MainToken()`-Cast: `(int)Button` ohne Bounds-Check — bei ungültigem Enum-Wert undefiniertes Verhalten (geerbt vom `InputAnalyzer`-Problem)

---

## Abhängigkeiten

| Abhängigkeit | Typ | Zweck |
|---|---|---|
| `InputAnalyzer` | Internes Modul | Einzige Evaluation-Quelle für alle Binding-Methoden |
| `InputToken` / `InputChord` | Abstraktion | Geräteunabhängige Token-Struktur für `IsDown`/`IsPressed` |
| `InputDeviceType` | Abstraktion | Enum zur Token-Konstruktion in `ModifiersDown` |
| `InputConstants.DefaultDeadzone` | Internes Modul | Default-Deadzone für `GamepadAxisBinding` |
| `KeyCode` / `MouseButton` / `GamepadButton` / `GamepadAxis` | Abstraktions-Enums | Typisierte Eingabe-Identifikation |

---

## Constraints

- **Immutability nach Konstruktion:** Alle Binding-Properties sind `get`-only (außer `GamepadAxisBinding.Deadzone` mit `init`) — keine Mutation zur Laufzeit vorgesehen
- **Modifier-Typ ist gerätegebunden:** `KeyBinding`-Modifier sind immer `KeyCode[]`, `MouseButtonBinding`-Modifier immer `MouseButton[]` — kein Cross-Device-Modifier möglich ohne eigene `InputChord`-Nutzung
- **Kein Frame-State in Bindings:** Bindings sind zustandslos; sie lesen ausschließlich aus dem übergebenen `InputAnalyzer` — keine internen Zeitstempel oder Zustandsvariablen
- **`GamepadAxisBinding.IsPressed` ≠ echter Rising-Edge:** Identisch mit `IsHeld`; für "Axis just crossed threshold" bräuchte man Vorframe-Wert

---

## Fehlerfälle / Edge Cases

| Szenario | Verhalten |
|---|---|
| **`IsReleased` bei Button-Bindings ist falsch implementiert** | Alle drei (`KeyBinding`, `MouseButtonBinding`, `GamepadButtonBinding`) rufen `analyzer.IsPressed(MainToken())` statt `analyzer.IsReleased(MainToken())` auf — `IsReleased` verhält sich wie `IsPressed` |
| Modifier losgelassen, Main noch gehalten | `IsHeld` gibt `false` zurück — Modifier-Check verhindert Aktivierung; konsistentes Verhalten, aber evtl. unerwartet |
| Modifier gedrückt, Main noch nicht | `IsPressed` gibt `false` zurück — korrekt |
| `GamepadAxisBinding.IsPressed` bei dauerhaft gehaltener Achse | Gibt jeden Frame `true` zurück — kein echter JustPressed; Aufrufer muss selbst filtern |
| `Serialize` mit leeren Modifiers | `Modifiers.Append(Button)` → nur Button im String, z.B. `Key:W` — korrekt |
| Zwei identische Modifier im Array | `All()` prüft beide, `IsDown` ist idempotent — kein Fehler, redundante Prüfung |

---

## Offene Punkte / TODOs

- **`IsReleased` ist in allen drei Button-Bindings falsch:** `analyzer.IsPressed(MainToken())` statt `analyzer.IsReleased(MainToken())` — `IsReleased` feuert beim Press, nicht beim Release. Dies ist ein echter funktionaler Bug in `KeyBinding`, `MouseButtonBinding` und `GamepadButtonBinding`
- **`GamepadAxisBinding` hat keinen echten Rising-Edge:** `IsPressed` und `IsHeld` sind identisch — für Threshold-Crossing-Detection wäre ein Vorframe-Wert nötig
- **Kein Deserialisierungs-Support:** `Serialize()` ist vorhanden, aber kein `Deserialize(string)` / Factory — Rebinding aus Konfigurationsdateien nicht vollständig implementiert
- **Cross-Device-Modifier nicht unterstützt:** Ein `KeyBinding` mit Gamepad-Modifier (z.B. Bumper + Taste) ist über diese Klassen nicht abbildbar — nur über direkten `InputChord`-Einsatz
- **`Deadzone` als `init`-Property:** Kann nur per Object-Initializer gesetzt werden, nicht über den Konstruktor — inkonsistent mit allen anderen Binding-Klassen die Deadzone nicht exponieren