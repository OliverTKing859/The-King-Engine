# Todo / Bug / Optimierung Analyse Titel: 'Input Core Pipeline'

## AI Information (nicht zur Doku hinzufügen)

### Rolle

Du bist mein technischer Sparring-Partner für CyA,
einem großen Voxel-Game, in C# 14 / .NET 10 mit Silk.NET.

### Deine Aufgabe

Analysiere den bereitgestellten Code / Class / System / Subsystem
und erstelle eine Todo / Bug Fix / Optimierungs-Dokumentation.

### Architektur Problem und Vorschläge

Gebe mir vorschläge wie man in dem System bereich sich auf DI und Events aufbauen kann.
Und schreibe Explizit auf wo sich noch Abhängigkeiten zwischen Speicher, Mesh, Rendering aufhält.

Warum? Um das Projekt als einer der besten, stabilsten und Performantesten Games zu erschaffen? 😉.

---

## Analyse Reihenfolge

### 1. BUGS & Kritische Probleme

| Betroffene Klasse      | Priorität  | Problem                                                        | Grund                                             |
| ---------------------- | ---------- | -------------------------------------------------------------- | ------------------------------------------------- |
| `InputState`           | 🔴 HOCH    | `TriggerValues` wird niemals beschrieben                       | Toter Zustandsspeicher / inkonsistente Datenbasis |
| `InputState`           | 🔴 HOCH    | `Axes` kann `KeyNotFoundException` erzeugen                    | Query-Layer könnte direkt indexieren              |
| `InputState`           | 🟡 MITTEL  | `BeginFrame()` mehrfach pro Frame zerstört Snapshot-Konsistenz | JustPressed/Released wird unbrauchbar             |
| `InputState`           | 🟡 MITTEL  | Keine Schutzmechanismen gegen falsche Thread-Nutzung           | Race Conditions bei zukünftigem Async-Input       |
| `GamepadAxisConverter` | 🟢 NIEDRIG | Converter besitzt keine echte Funktionalität                   | Wartungsaufwand ohne Mehrwert                     |
| `InputState`           | 🟢 NIEDRIG | `EndFrame()` leer                                              | Kann falsche Erwartungen im Lifecycle erzeugen    |

---

### 2. 🟤 Performance Probleme / 🔵 Speicher Leaks

| Betroffene Klasse  | Priorität  | Problem                                                       | Lösung                                          |
| ------------------ | ---------- | ------------------------------------------------------------- | ----------------------------------------------- |
| `InputState`       | 🟡 MITTEL  | `HashSet.Clear + UnionWith` pro Frame erzeugt unnötige Arbeit | Double-Buffering oder Referenz-Swap nutzen      |
| `InputState`       | 🟡 MITTEL  | `Dictionary<GamepadAxis,float>` für kleine feste Enum-Menge   | Enum-indexiertes Array verwenden                |
| `InputState`       | 🟡 MITTEL  | `HashSet<T>` für kleine feste Inputs relativ teuer            | `BitMask` / `Span<bool>` prüfen                 |
| `InputState`       | 🟡 MITTEL  | `MouseDelta` erzeugt neue Struct-Instanz bei jedem Move       | Direktes Feld-Update nutzen                     |
| `KeyConverter`     | 🟢 NIEDRIG | Sehr großer `switch` wird schwer wartbar                      | `FrozenDictionary` oder SourceGenerator-Mapping |
| `GamepadConverter` | 🟢 NIEDRIG | `Button.Name`-String-basierte Konvertierung im Device         | Direkte Enum-Mappings bevorzugen                |
| Gesamtes Subsystem | 🟢 NIEDRIG | Keine Input-Event-Queue vorhanden                             | Event Burst kann direkt Game Logic treffen      |

---

### 3. TODOs

| Betroffene Klasse      | Todo                                            | Aufwand   |
| ---------------------- | ----------------------------------------------- | --------- |
| `InputState`           | `TriggerValues` korrekt befüllen oder entfernen | 🟢 Klein  |
| `InputState`           | Sicheres Axis-Query-System (`TryGetValue`)      | 🟢 Klein  |
| `InputState`           | Frame-Guard gegen mehrfaches `BeginFrame()`     | 🟡 Mittel |
| `InputState`           | Input-Smoothing Hooks in `EndFrame()`           | 🟡 Mittel |
| `GamepadAxisConverter` | Entfernen oder echte Mapping-Logik ergänzen     | 🟢 Klein  |
| Gesamtes Subsystem     | InputQuery-Layer für sichere Abfragen           | 🟡 Mittel |
| Gesamtes Subsystem     | Event Queue zwischen Devices und State          | 🟡 Mittel |
| Gesamtes Subsystem     | Deadzone-System für Analogsticks                | 🟡 Mittel |

---

### 4. Optimierungsvorschläge

#### Architektur / DI

| Bereich         | Vorschlag                                  | Grund                              |
| --------------- | ------------------------------------------ | ---------------------------------- |
| InputState      | Nur Zustand speichern, keine Query-Logik   | Saubere Layer-Trennung             |
| InputQuery      | Separater readonly Query-Service           | Gameplay entkoppelt vom Speicher   |
| Converter       | Zentral im Startup registrieren            | Backend austauschbar               |
| Devices → State | Nur über `IInputSink` kommunizieren        | Gute Abstraktion bereits vorhanden |
| Input Pipeline  | Event Queue zwischen Device und State      | Stabilere Frame-Synchronisation    |
| Frame Lifecycle | `InputManager` exklusiv für Begin/EndFrame | Verhindert Lifecycle-Fehler        |

#### C#14 / .NET 10

| Bereich         | Vorschlag                                 | Grund                              |
| --------------- | ----------------------------------------- | ---------------------------------- |
| Keyboard State  | Bitset statt `HashSet<KeyCode>`           | Sehr schnelle Lookup-Zeit          |
| Mouse Buttons   | Bitmask statt HashSet                     | Weniger Speicher / weniger Hashing |
| Gamepad Buttons | Bitmask statt HashSet                     | Fixed-Size Daten ideal dafür       |
| Axis Storage    | `float[]` statt Dictionary                | Kein Hash-Lookup                   |
| Converter       | `FrozenDictionary` für statische Mappings | Optimierte readonly Lookups        |
| Query Layer     | `readonly ref struct` Query Views         | Keine unnötigen Kopien             |
| Delta Update    | Direkte Addition statt neue Struct        | Weniger temporäre Werte            |

#### Event Architektur

| Bereich       | Vorschlag                              | Grund                      |
| ------------- | -------------------------------------- | -------------------------- |
| Devices       | Nur rohe Hardwareevents liefern        | Klare Verantwortlichkeiten |
| InputState    | Keine Business-Logik                   | Reiner Speichercontainer   |
| Gameplay      | Nur über Query-Layer lesen             | Entkopplung                |
| Event Queue   | Frame-stabile Reihenfolge garantieren  | Keine Event-Race-Probleme  |
| Async Zukunft | Lockfreie RingBuffer-Queue vorbereiten | Skalierbarkeit             |

#### Speicher / Rendering / Mesh Abhängigkeiten

| Bereich                | Status                                         |
| ---------------------- | ---------------------------------------------- |
| Speicher-Abhängigkeit  | Starke Zustandskopplung innerhalb `InputState` |
| Rendering-Abhängigkeit | Keine direkte Rendering-Abhängigkeit           |
| Mesh-Abhängigkeit      | Keine                                          |
| GPU-Abhängigkeit       | Keine                                          |
| Async-Abhängigkeit     | Noch vollständig synchron                      |
| ECS-Abhängigkeit       | Keine direkte ECS-Kopplung                     |
| Threading-Abhängigkeit | Vollständig Main-Thread basiert                |

#### Konkreter Fix für Axis-Zugriff

```csharp id="pukfnj"
public bool TryGetAxis(GamepadAxis axis, out float value)
{
    return Axes.TryGetValue(axis, out value);
}
```

#### Konkreter Fix für BeginFrame-Schutz

```csharp id="xowjsk"
private ulong lastFrameId;

internal void BeginFrame(ulong frameId)
{
    if (frameId == lastFrameId)
        return;

    lastFrameId = frameId;

    // Snapshot logic...
}
```

---

### 5. Checkliste

#### 🔴 Sofort

* [ ] `TriggerValues` entfernen oder korrekt integrieren
* [ ] Sicheren Axis-Zugriff implementieren
* [ ] BeginFrame-Lifecycle absichern
* [ ] Query-Layer von Speichercontainer trennen

#### 🟡 Später

* [ ] Bitmask/Input-Arrays statt HashSets prüfen
* [ ] Event Queue einführen
* [ ] Deadzone- und Smoothing-System ergänzen
* [ ] Async-fähige Input-Pipeline vorbereiten

#### 🟢 Nice to have

* [ ] `GamepadAxisConverter` vereinfachen
* [ ] FrozenDictionary für Converter testen
* [ ] Query-Views mit `readonly ref struct`
* [ ] Debug-Input-History ergänzen

---

## Erstellung / Aktualisierung der Dokumentation

| Version | Datum      | Kurze Beschreibung                       |
| ------- | ---------- | ---------------------------------------- |
| 1.0     | 28-04-2026 | Analyse für Input Core Pipeline erstellt |
