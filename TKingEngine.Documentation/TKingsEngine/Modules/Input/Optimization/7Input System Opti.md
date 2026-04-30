# Todo / Bug / Optimierung Analyse Titel: 'Input System (Gesamtsystem)'

## AI Information (nicht zur Doku hinzufügen)

### Rolle
Du bist mein technischer Sparring-Partner für CyA, einem großen Voxel-Game, in C# 14 / .NET 10 mit Silk.NET.

### Deine Aufgabe
Analysiere den bereitgestellten Code / Class / System / Subsystem und erstelle eine Todo / Bug Fix / Optimierungs-Dokumentation.

### Architektur Problem und Vorschläge
Das System ist aktuell funktional, aber stark prozedural gekoppelt. 

**Vorschläge für DI & Events:**
* **Manuelles DI:** Der `InputManager` sollte alle Subsysteme (`InputState`, `InputAnalyzer`, `InputRegistry`) via Konstruktor erhalten. Die Instanziierung erfolgt zentral in der `GameStartup.cs`.
* **Event-Bus:** Statt dass Gameplay-Systeme jeden Frame den `InputManager` pollen, sollte eine `InputEventDispatcher`-Schicht eingeführt werden, die auf `Action`-Events (Pressed/Released) reagiert.
* **Entkopplung:** * **Speicher:** `InputState` von der Logik trennen (reiner Data-Container).
    * **Rendering/Mesh:** Aktuell sauber entkoppelt, da keine Abhängigkeiten zu GL/GPU-Typen bestehen. Die Eingabe ist rein CPU-seitig.

### Regeln
* Beziehe dich NUR auf den bereitgestellten Code.
* Code-vorschläge in C# 14 / .NET 10.
* Manuelles explizites DI (Konstruktor-basiert).

---

## Analyse Reihenfolge

### 1. BUGS & Kritische Probleme

| Betroffene Klasse | Priorität | Problem | Grund |
|---|---|---|---|
| `InputManager` | 🟣 KRITISCH | `IsActionReleased()` ist funktionslos | Gibt immer `false` zurück; Logik fehlt komplett. |
| `Key/Mouse/GamepadBinding` | 🟣 KRITISCH | `IsReleased()` Logik ist invertiert | Ruft intern `IsPressed()` auf; feuert beim Drücken statt Loslassen. |
| `InputAction` | 🟣 KRITISCH | `LongPress` & `DoublePress` ohne Funktion | Enum-Werte vorhanden, aber in `EvaluateButton()` nicht implementiert. |
| `GamepadDevice` | 🔴 HOCH | Trigger-Flood | `OnGamepadButtonDown` feuert jeden Frame, solange Trigger > Threshold (fehlender State-Check). |
| `InputRegistry` | 🔴 HOCH | Nicht-deterministische Priorität | `OrderByDescending` auf Dictionaries ohne Sekundär-Sortierung ist bei gleicher Prio instabil. |
| `InputState` | 🔴 HOCH | `TriggerValues` ist toter Code | Feld existiert, wird aber niemals beschrieben (Dateninkonsistenz). |

---

### 2. 🟤 Performance Probleme / 🔵 Speicher Leaks

| Betroffene Klasse | Priorität | Problem | Lösung |
|---|---|---|---|
| `InputRegistry` | 🔴 HOCH | LINQ in `Process()` | `Where` und `OrderBy` pro Frame erzeugen Allocations. Auf `List<T>` mit In-Place Sortierung umstellen. |
| `InputAnalyzer` | 🟡 MITTEL | LINQ in `UpdateHold()` | `current.ToList()` erzeugt unnötige Heap-Allocations im Hotpath. |
| `InputManager` | 🟡 MITTEL | Doppelte Dictionary-Lookups | `IsActionPressed` sucht erst in Registry und dann in der Map. Action-Referenzen cachen. |
| `InputBinding` | 🟢 NIEDRIG | `Enum.ToString()` | Serialisierung nutzt langsame Reflection-basierte String-Konvertierung. |

---

### 3. TODOs

| Betroffene Klasse | Todo | Aufwand |
|---|---|---|
| `InputAnalyzer` | Radiale Deadzone für Sticks implementieren | 🟡 Mittel |
| `InputDevice` | Hot-Plug Support (Geräte während Laufzeit) | 🔴 Groß |
| `InputBinding` | Deserialisierung / Factory für Rebinding | 🟡 Mittel |
| `InputManager` | `IsActionHeld` von `Pressed` semantisch trennen | 🟢 Klein |

---

### 4. Optimierungsvorschläge

* **Caching:** Gameplay-Systeme sollten sich beim Start eine `InputAction`-Referenz vom `InputManager` holen, statt jeden Frame per String-Lookup (`"Jump"`) zu suchen.
* **Struct-Usage:** `InputChord` und `InputToken` konsequent als `readonly struct` führen, um Stack-Zuweisungen zu optimieren.
* **In-Place Transformation:**
```csharp
// ✅ Fix für Registry Process (Manual DI & Performance)
public void Process(InputAnalyzer analyzer)
{
    // sortedMaps ist eine vor-sortierte Liste, kein LINQ pro Frame
    for (int i = 0; i < _activeMaps.Count; i++)
    {
        _activeMaps[i].Evaluate(analyzer);
    }
}
```

---

### 5. Checkliste

#### 🔴 Sofort
- [ ] `IsReleased` Bug in allen Binding-Klassen beheben.
- [ ] `IsActionReleased` im `InputManager` implementieren.
- [ ] Trigger-Zustandsvergleich im `GamepadDevice` einbauen (Flankenerkennung).
- [ ] LINQ aus `InputRegistry.Process()` entfernen.

#### 🟡 Später
- [ ] `LongPress` und `DoublePress` Evaluation in `InputAction` nachrüsten.
- [ ] Konstruktor-basiertes DI in `InputManager` für Subsysteme umsetzen.
- [ ] `TriggerValues` im `InputState` entweder befüllen oder entfernen.
- [ ] Radiale Deadzone Berechnung hinzufügen.

#### 🟢 Nice to have
- [ ] String-Cache für Binding-Serialisierung.
- [ ] Multi-Device Support (Gamepad Index > 0).
- [ ] `ActionHandle` System (int statt string) für schnellere Lookups.

---

## Erstellung / Aktualisierung der Dokumentation
| Version | Datum | Kurze Beschreibung |
|---|---|---|
| 1.1 | 28-04-2026 | Zusammenfassung aller Subsystem-Optimierungen und kritischen Bugfixes |