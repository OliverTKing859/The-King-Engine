# Dokumentation Titel: `InputManager`

## Kurzbeschreibung

Der `InputManager` ist das zentrale Orchestrierungs-System der gesamten Input-Pipeline innerhalb der Engine.
Er verwaltet Input-Geräte, synchronisiert den Frame-Lebenszyklus des Input-Systems, analysiert Rohdaten und verarbeitet registrierte Input-Actions über das `InputRegistry`-Subsystem.
Das System integriert sich direkt in den Engine-Lifecycle (`Initialize`, `PreTick`, `PostTick`) und bildet die Haupt-Fassade für Gameplay-Input-Abfragen.

---

## Zweck

Der `InputManager` existiert, um sämtliche Eingabeverarbeitung der Engine zentral zu koordinieren und zu standardisieren.

Ziele des Systems:

* Einheitliche Verarbeitung aller Input-Geräte
* Entkopplung von Hardware und Gameplay
* Frame-basierte Synchronisierung des Input-States
* Bereitstellung eines actionbasierten Input-Systems
* Zentrale Verwaltung der Input-Pipeline

Das System verhindert direkte Geräteabfragen innerhalb von Gameplay-Systemen und reduziert dadurch Kopplung sowie Plattformabhängigkeiten.

---

## Verantwortlichkeiten

* Verwaltung registrierter Input-Geräte
* Initialisierung und Freigabe aller Geräte
* Verwaltung des globalen `InputState`
* Ausführung der Input-Pipeline pro Frame
* Aktualisierung des `InputAnalyzer`
* Verarbeitung aller registrierten `InputActionMap`s
* Bereitstellung einer Gameplay-Fassade (`IInput`)
* Registrierung von Engine-Standardinputs
* Lifecycle-Integration in die Engine

### Nicht-Verantwortlichkeiten

* Kein direktes Rendering
* Keine Gameplay-Logik
* Keine Fensterverwaltung
* Keine UI-Input-Priorisierung
* Keine Persistenz von Keybindings
* Kein Multiplayer-Input-Replay
* Keine Thread-Synchronisierung zwischen Geräten
* Kein OS-spezifisches Low-Level-Input-Handling

---

## Architektur

### High-Level Aufbau

Das System basiert auf einer modularen OOP-Architektur mit klar getrennten Verantwortlichkeiten.

### Architektur-Layer

```text
Input Devices
    ↓
InputState
    ↓
InputAnalyzer
    ↓
InputRegistry
    ↓
InputActionMap
    ↓
Gameplay / Engine Systems
```

### Komponenten

| Komponente       | Aufgabe                               |
| ---------------- | ------------------------------------- |
| `InputManager`   | Orchestrierung der gesamten Pipeline  |
| `InputState`     | Speicherung roher Input-Zustände      |
| `InputAnalyzer`  | Interpretation von Zustandsänderungen |
| `InputRegistry`  | Verwaltung aller Action-Maps          |
| `InputActionMap` | Gruppierung logischer Input-Actions   |
| `IInputDevice`   | Hardware-Abstraktion                  |

### Datenfluss

Das System arbeitet framebasiert:

1. Geräte liefern Rohdaten
2. `InputState` speichert Zustände
3. `InputAnalyzer` interpretiert Änderungen
4. `InputRegistry` evaluiert Actions
5. Gameplay fragt fertige Actions ab

---

## Datenstrukturen

### `InputState`

Speichert rohe Geräteinformationen und temporäre Frame-Zustände.

```csharp
class InputState
{
    // Keyboard
    // Mouse
    // Gamepad
    // Frame buffers
}
```

---

### `InputAnalyzer`

Interpretiert Zustandsänderungen:

```csharp
class InputAnalyzer
{
    // Pressed
    // Released
    // Held
    // Axis calculations
}
```

---

### `InputRegistry`

Globale Verwaltung aller Action-Maps:

```csharp
class InputRegistry
{
    Dictionary<string, InputActionMap> maps;
}
```

---

### `IInputDevice`

Hardware-Abstraktion:

```csharp
interface IInputDevice
{
    void Initialize();
    void Poll(InputState state);
    void RegisterEvents(InputState state);
}
```

---

## Pipeline des Systems

### Pipeline

```mermaid
graph TD
    A[Engine Start] --> B[Attach Input Devices]
    B --> C[Initialize Devices]
    C --> D[Register Device Events]
    D --> E[Register Default Actions]

    E --> F[TickPre]

    F --> G[BeginFrame]
    G --> H[Poll Devices]
    H --> I[Update Analyzer]
    I --> J[Process Registry]
    J --> K[Evaluate Action Maps]

    K --> L[Gameplay Queries Actions]

    L --> M[TickPost]
    M --> N[EndFrame]

    N --> O[Next Frame]
```

### Pipeline Beschreibung

1. Geräte werden an den `InputManager` angehängt
2. Während `Initialize()` werden Geräte initialisiert
3. Geräte registrieren Events im `InputState`
4. Standard-Inputmaps werden erstellt
5. Pro Frame startet `TickPre()`
6. `InputState.BeginFrame()` setzt temporäre Zustände zurück
7. Geräte werden gepollt
8. `InputAnalyzer` verarbeitet Zustandsänderungen
9. `InputRegistry` evaluiert registrierte Actions
10. Gameplay-Systeme fragen Actions über `IInput` ab
11. `TickPost()` beendet den Frame
12. `InputState.EndFrame()` finalisiert Zustände

### Fehlerfälle

* Keine Geräte registriert
* Geräteinitialisierung schlägt fehl
* Fehlerhafte Geräte liefern inkonsistente Zustände
* Fehlende Action-Maps
* Doppelte Actions

---

## Inputs / Outputs

### Inputs

* Tastaturzustände
* Mauszustände
* Gamepadzustände
* Frame Delta Time
* Geräteevents
* Registrierte Input-Actions

### Outputs

* Analysierte Input-States
* Aktivierte Actions
* Gameplay-Input-Abfragen
* Logging-Ausgaben

---

## Abhängigkeiten

* `ILogger`
* `IInputDevice`
* `InputState`
* `InputAnalyzer`
* `InputRegistry`
* `IInitializable`
* `IPreTickable`
* `IPostTickable`
* `IDisposable`

---

## State / Determinismus

Das System ist größtenteils deterministisch.

### Eigenschaften

| Eigenschaft      | Verhalten |
| ---------------- | --------- |
| Deterministisch  | Ja        |
| Random erlaubt   | Nein      |
| Frame-dependent  | Ja        |
| Echtzeitabhängig | Ja        |
| Event-driven     | Teilweise |

### Hinweise

Das Verhalten hängt von:

* Geräte-Timing
* Polling-Reihenfolge
* Delta-Time
* OS-Inputevents

ab.

---

## Constraints (falls vorhanden)

### Performance Limits

* `TickPre()` liegt im kritischen Framepfad
* Keine unnötigen Allokationen erlaubt
* Logging innerhalb von `TickPre()` vermeiden
* LINQ möglichst vermeiden

### Threading Regeln

* Aktuell ausschließlich Single-Threaded
* Gerätezugriffe nicht thread-safe

### Speicherregeln

* Geräte bleiben persistent registriert
* Keine automatische Gerätefreigabe
* Temporäre Framebuffers werden wiederverwendet

---

## Fehlerfälle / Edge Cases

* `Initialize()` ohne Geräte
* Geräte liefern ungültige Daten
* Geräte werden doppelt attached
* `Dispose()` mehrfach aufgerufen
* Actions existieren nicht
* Input während Geräteverlust
* Frame-Desynchronisierung
* Unterschiedliche Pollingraten von Geräten

---

## Erweiterbarkeit

Das System kann erweitert werden durch:

* Neue Gerätetypen (`VR`, `Touch`, `SteeringWheel`)
* Rebinding-Systeme
* Multiplayer-Input-Layer
* Input-Recording / Replay
* Netzwerk-Input-Synchronisierung
* Context-/Layer-basierte Inputsysteme
* UI-Input-Consumption
* Hotplugging von Geräten

---

## Coding Konventionen

### Architektur

* Klare Trennung zwischen State, Analyse und Mapping
* Keine Gameplay-Logik innerhalb des Input-Systems
* Geräte ausschließlich über Interfaces anbinden

### Namenskonventionen

| Typ            | Konvention            |
| -------------- | --------------------- |
| Klassen        | PascalCase            |
| Interfaces     | `I` Prefix            |
| Private Felder | camelCase             |
| Actions        | PascalCase String IDs |

### Kommentarstil

* XML-Dokumentation für Public APIs
* Pipeline-Kommentare mit klarer Schrittstruktur
* Kritische Pfade markieren

---

## Offene Punkte / TODOs

* `IsActionReleased()` implementieren
* Hotplugging-Support
* Input-Rebinding-System
* JSON/Input-Profil-Serialization
* Allocation-freie Registry-Verarbeitung
* Deterministische Prioritätsauswertung
* Thread-Safety evaluieren
* UI/Input-Consumption-System
* Input-Layer-Stacks
* Multiplayer-Input-Support

---

## Lange Beschreibung (was genau macht mein System da)

Der `InputManager` bildet die zentrale Laufzeitinstanz der gesamten Inputarchitektur.

Er verbindet Hardware-Geräte mit dem abstrahierten Gameplay-Input-System und sorgt dafür, dass Eingaben framekonsistent verarbeitet werden.

Das System arbeitet in mehreren Schichten:

### 1. Geräteebene

Geräte implementieren `IInputDevice` und liefern rohe Hardwarezustände.

Beispiele:

* Tastatur
* Maus
* Gamepad

Diese Geräte kennen keine Gameplay-Actions.

---

### 2. `InputState`

Der `InputState` dient als zentraler Speicher aller aktuellen Eingabedaten.

Er speichert:

* gedrückte Tasten
* Mausbewegungen
* Axis-Werte
* temporäre Frame-Flags

Diese Ebene ist rein datenorientiert.

---

### 3. `InputAnalyzer`

Der Analyzer interpretiert rohe Zustandsänderungen.

Beispiele:

* Taste wurde gedrückt
* Taste wurde gehalten
* Taste wurde losgelassen
* Axis wurde bewegt

Dadurch wird Gameplay von Hardwaredetails entkoppelt.

---

### 4. `InputRegistry`

Die Registry verwaltet logische Actions.

Beispiele:

* `MoveForward`
* `Jump`
* `Sprint`

Mehrere Geräte können dieselbe Action triggern.

---

### 5. Gameplay-Fassade

Gameplay-Systeme greifen niemals direkt auf Geräte zu.

Stattdessen fragen sie:

```csharp
input.IsActionPressed("Jump");
```

Dadurch bleibt Gameplay:

* geräteunabhängig
* testbar
* austauschbar
* erweiterbar

---

## Erstellung / Aktualisierung der Dokumentation

| Version | Datum      | Kurze Beschreibung                                            |
| ------- | ---------- | ------------------------------------------------------------- |
| 1.0     | 28-04-2026 | Initiale technische Dokumentation des `InputManager` erstellt |
