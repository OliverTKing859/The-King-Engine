# Todo / Bug / Optimierung Analyse Titel: 'SilkNet Input Devices'

## Analyse Reihenfolge

### 1. BUGS & Kritische Probleme

| Betroffene Klasse     | Priorität  | Problem                                                             | Grund                                                                      |
| --------------------- | ---------- | ------------------------------------------------------------------- | -------------------------------------------------------------------------- |
| `GamepadDevice`       | 🔴 HOCH    | ~~Trigger senden jedes Frame dauerhaft `OnGamepadButtonDown`~~        | Kein Zustandsvergleich → Gameplay-Inputs können mehrfach feuern            |
| `GamepadDevice`       | 🔴 HOCH    | ~~Unterschiedliche `sink`-Verwendung zwischen `Poll()` und Events~~   | Poll nutzt Parameter, Events nutzen `this.sink` → Inkonsistentes Verhalten |
| `MouseDevice`         | 🟡 MITTEL  | ~~`RegisterEvents()` vor `Initialize()` erzeugt falsches erstes Delta~~   | `lastPosition` wird erst in `Initialize()` gesetzt                         |
| `KeyboardDevice`      | 🟡 MITTEL  | ~~Mehrfaches `RegisterEvents()` möglich~~                              | Doppelte Event-Registrierungen verursachen doppelte Inputs                 |
| `MouseDevice`         | 🟡 MITTEL  | ~~Mehrfaches `RegisterEvents()` möglich~~                              | Event-Handler werden mehrfach hinzugefügt                                  |
| `GamepadDevice`       | 🟡 MITTEL  | ~~Mehrfaches `RegisterEvents()` möglich~~                              | Mehrfaches Button-Feuern möglich                                           |
| `MouseDevice`         | 🟡 MITTEL  | ~~`Confined` und `ConfinedHidden` nicht korrekt implementiert~~        | Kein echtes Cursor-Confinement vorhanden                                   |
| `GamepadDevice`       | 🟢 NIEDRIG | Gamepad wird nur einmal bei Konstruktion erkannt                       | Gerät nach Start nicht nutzbar                                             |
| `SilkNetInputFactory` | 🟢 NIEDRIG | ~~Factory erstellt immer alle Geräte~~                                 | Keine Konfiguration / kein selektives Aktivieren möglich                   |

---

### 2. 🟤 Performance Probleme / 🔵 Speicher Leaks

| Betroffene Klasse  | Priorität  | Problem                                          | Lösung                                            |
| ------------------ | ---------- | ------------------------------------------------ | ------------------------------------------------- |
| `GamepadDevice`    | 🔴 HOCH    | ~~Trigger-Events feuern permanent pro Frame~~        | Zustands-Cache (`bool previousPressed`) einführen |
| `KeyboardDevice`   | 🟡 MITTEL  | ~~Event-Registrierung kann mehrfach erfolgen~~       | `isRegistered`-Flag verwenden                     |
| `MouseDevice`      | 🟡 MITTEL  | ~~Event-Registrierung kann mehrfach erfolgen~~       | `isRegistered`-Flag verwenden                     |
| `GamepadDevice`    | 🟡 MITTEL  | ~~Event-Registrierung kann mehrfach erfolgen~~       | `isRegistered`-Flag verwenden                     |
| `MouseDevice`      | 🟡 MITTEL  | ~~Jeder Move erzeugt neue `Vec2D<float>` Instanzen~~ | `readonly struct` prüfen / aggressive Inlining    |
| `GamepadDevice`    | 🟡 MITTEL  | ~~Poll sendet immer alle Axis-Werte~~                | Delta-/Threshold-basierte Axis-Updates senden     |
| Gesamtes Subsystem | 🟡 MITTEL  | Keine Hot-Plug-Erkennung                         | Geräte dynamisch registrieren/unregistrieren      |
| Gesamtes Subsystem | 🟢 NIEDRIG | ~~Viele Logger-Calls bei Lifecycle~~                 | Conditional Debug Logging nutzen                  |
| Gesamtes Subsystem | 🟢 NIEDRIG | ~~Keine zentrale Dispose-Kontrolle~~                 | InputManager sollte alle Geräte zentral disposen  |

---

### 3. TODOs

| Betroffene Klasse     | Todo                                       | Aufwand   |
| --------------------- | ------------------------------------------ | --------- |
| `GamepadDevice`       | Trigger-Flankenerkennung implementieren    | 🟡 Mittel |
| `GamepadDevice`       | Hot-Plug-Unterstützung ergänzen            | 🔴 Groß   |
| `MouseDevice`         | Echte Cursor-Confinement-Implementierung   | 🟡 Mittel |
| `SilkNetInputFactory` | Multi-Device-Unterstützung                 | 🔴 Groß   |
| Gesamtes Subsystem    | Device Discovery dynamisch machen          | 🔴 Groß   |
| Gesamtes Subsystem    | Einheitliche Sink-Verwaltung               | 🟢 Klein  |
| Gesamtes Subsystem    | Doppel-Registrierung absichern             | 🟢 Klein  |
| Gesamtes Subsystem    | Thread-Safety dokumentieren oder absichern | 🟡 Mittel |

---

### 4. Optimierungsvorschläge

#### Architektur / DI

| Bereich           | Vorschlag                                                                     | Grund                           |
| ----------------- | ----------------------------------------------------------------------------- | ------------------------------- |
| Device-Erstellung | `SilkNetInputFactory` nur erzeugen lassen, Registrierung extern               | Factory bleibt rein konstruktiv |
| Input-Lifecycle   | Zentraler `InputManager` sollte Geräte initialisieren / registrieren / pollen | Klare Verantwortlichkeiten      |
| Event-System      | Geräte nur rohe Events senden → InputPipeline verarbeitet Logik               | Entkopplung von Gameplay        |
| Sink-System       | Nur EIN Sink pro Device zulassen                                              | Konsistenter Event-Fluss        |
| Poll-System       | Polling zentral im `InputManager.Update()`                                    | Einheitlicher Frame-Ablauf      |
| Konfiguration     | `InputDeviceOptions` als readonly config struct                               | Kein hartes Verhalten im Device |
| Hot-Plug          | Event-System für `OnDeviceConnected` / `OnDeviceDisconnected`                 | Skalierbare Geräteverwaltung    |

#### C#14 / .NET 10

| Bereich        | Vorschlag                                              | Grund                              |
| -------------- | ------------------------------------------------------ | ---------------------------------- |
| Device-Klassen | `sealed` bereits korrekt                               | Ermöglicht bessere JIT-Optimierung |
| Logger Strings | `LoggerMessage`-Pattern ähnliches internes Caching     | Weniger String-Allokationen        |
| Polling        | `AggressiveInlining` für kleine Helper                 | Weniger Funktions-Overhead         |
| Trigger-State  | `BitMask` oder `bool` Cache                            | Weniger unnötige Events            |
| Mouse Delta    | `Vector2` direkt weiterreichen falls Engine kompatibel | Weniger Konvertierungen            |
| Input Events   | `readonly struct` Eventdaten                           | Weniger Heap Pressure              |
| Collections    | `FrozenDictionary` für Converter-Maps                  | Schnellere Lookup-Zeit             |
| Factory        | `ReadOnlySpan<IInputDevice>` intern prüfen             | Weniger temporäre Allokationen     |

#### Event Architektur

| Bereich        | Vorschlag                                     | Grund                        |
| -------------- | --------------------------------------------- | ---------------------------- |
| Keyboard       | Nur Raw-Key Events senden                     | Keine Engine-Logik im Device |
| Mouse          | Cursor-Modus als eigenes Event-System         | Entkopplung vom Device       |
| Gamepad        | Analog + Digital strikt trennen               | Sauberere API                |
| Input Pipeline | Event Queue zwischen Device und Gameplay      | Thread-/Frame-Stabilität     |
| Gameplay       | Action Mapping außerhalb des Input-Subsystems | Saubere Layer-Trennung       |

#### Speicher / Rendering / Mesh Abhängigkeiten

| Bereich                | Status                                      |
| ---------------------- | ------------------------------------------- |
| Speicher-Abhängigkeit  | Keine direkte RAM-/Cache-Kopplung vorhanden |
| Mesh-Abhängigkeit      | Keine Mesh-Abhängigkeit vorhanden           |
| Rendering-Abhängigkeit | Nur Cursor-Modus indirekt fensterabhängig   |
| GPU-Abhängigkeit       | Keine                                       |
| Async-Abhängigkeit     | Keine Async-Pipeline vorhanden              |
| ECS-Kopplung           | Keine direkte ECS-Abhängigkeit              |
| Threading-Abhängigkeit | Vollständig an Window-Thread gekoppelt      |

#### Konkreter Fix für Trigger-Flanken

```csharp
private bool leftTriggerPressed;
private bool rightTriggerPressed;

private void HandleTriggerButton(
    float value,
    ref bool previousState,
    GamepadButton button,
    IInputSink sink)
{
    bool current = value >= TriggerThreshold;

    if (current == previousState)
        return;

    previousState = current;

    if (current)
        sink.OnGamepadButtonDown(button);
    else
        sink.OnGamepadButtonUp(button);
}
```

---

### 5. Checkliste

#### 🔴 Sofort

* [X] Trigger-Flankenerkennung implementieren
* [X] Sink-Inkonsistenz im `GamepadDevice` beheben
* [X] Mehrfach-Registrierung absichern
* [X] Erstes Mouse-Delta absichern

#### 🟡 Später

* [ ] Hot-Plug-System implementieren
* [ ] Multi-Device-Support ergänzen
* [ ] Event Queue zwischen Input und Gameplay*
* [X] Delta-basiertes Axis-Polling

#### 🟢 Nice to have

* [ ] Config-System für Devices
* [X] Cursor-Confinement verbessern
* [ ] Logging optimieren ('IF DEBUG' später)
* [ ] Converter auf `FrozenDictionary` umstellen

---
*
- Wegen performance sollte man diesen Punkt nochmal überdenken.

---

## Erstellung / Aktualisierung der Dokumentation

| Version | Datum      | Kurze Beschreibung                         |
| ------- | ---------- | ------------------------------------------ |
| 1.0     | 28-04-2026 | Analyse für SilkNet Input Devices erstellt |
