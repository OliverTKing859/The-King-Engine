Ja. Jetzt ist die Architektur deutlich klarer — und vor allem passt sie zu deiner bisherigen TKE-Philosophie: **Verantwortungen trennen, Ownership beim jeweiligen Modul lassen und Composition/Lifecycle nicht mit Fachlogik vermischen.**

Der entscheidende Punkt ist für mich deine Korrektur an `ConfigState`:

> **Es gibt keinen zentralen State-God.**  
> `ConfigModule` orchestriert den Configuration-Lifecycle, aber die fachlichen Module besitzen ihren eigenen Zustand.

Damit würde ich den bisherigen Plan auch entsprechend korrigieren.

### Die Zielarchitektur

```text
                    ┌────────────────────┐
                    │    CONFIG FILES    │
                    │ Engine.toml         │
                    │ Window.toml         │
                    │ Input.toml          │
                    │ ...                 │
                    └─────────┬──────────┘
                              │
                         ConfigModule
                              │
                              ▼
                  ┌──────────────────────┐
                  │ Configuration State  │
                  │                      │
                  │ desired values       │
                  └──────────┬───────────┘
                             │
               ┌─────────────┼─────────────┐
               ▼             ▼             ▼
            Window        Graphics        Input
               │
               ▼
        WindowConfigState
               │
               ▼
          Runtime State
               │
        successful change
               │
               ▼
        Configuration State
               │
               ▼
          ConfigModule
               │
               ▼
              FILE


Core Hot Reload
       │
       │ detects external changes
       ▼
ConfigModule / Config Pipeline
       │
       ▼
Configuration State
       │
       ▼
betroffenes Modul
```

Und damit haben wir **vier sauber getrennte Verantwortungen**:

|Bestandteil|Verantwortung|
|---|---|
|**ConfigModule**|Configuration-Lifecycle orchestrieren, Dateien lesen/schreiben, Configuration-State bereitstellen|
|**Infrastructure**|TOML/Text technisch übersetzen|
|**Core Hot Reload**|externe Dateiänderungen erkennen und stabilisieren|
|**Fachmodule**|ihre eigene Configuration interpretieren, eigenen State besitzen und Änderungen anwenden|

Wichtig ist dabei:

**`ConfigModule` weiß nicht, wie Window funktioniert.**

**`WindowModule` weiß nicht, wie TOML funktioniert.**

**`Core.HotReload` weiß nicht, dass eine Datei überhaupt Configuration enthält.**

**Infrastructure weiß nicht, was ein `WindowMode` bedeutet.**

Das ist genau die Entkopplung, die wir wollten.

---

# Unser neuer Phasenplan

Ich würde **nicht sofort implementieren**. Wir arbeiten wieder Phase für Phase und lassen OpenCode zunächst nur das jeweils definierte Ziel bearbeiten.

## Phase 0 — Architektur-Baseline korrigieren

Bevor wir Configuration anfassen:

- falsche Projektabhängigkeiten korrigieren
    
- `API`-Referenzen entsprechend deiner aktuellen Architektur prüfen
    
- aktuellen Build wiederherstellen
    
- aktive Typen gegen Dokumentation abgleichen
    
- Legacy-Configuration-Code identifizieren
    
- **keinen neuen Configuration-Code**
    

Das ist wichtig, damit wir nicht auf einem falschen Dependency-Modell aufbauen.

---

## Phase 1 — Configuration-Verantwortungen endgültig definieren

Hier wird **noch nichts groß refactored**.

Wir analysieren:

```text
ConfigModule
ConfigManager
ConfigRegistry
ConfigState
ConfigFacade
ConfigurationDocument
ConfigLoader
Parser
Writer
HotReload
```

und definieren exakt:

```text
Wer liest?
Wer schreibt?
Wer besitzt welchen State?
Wer darf beobachten?
Wer darf mutieren?
Wer darf persistieren?
```

Besonders wichtig:

### ConfigModule

Besitzt die **Configuration-Infrastruktur innerhalb der Engine**.

Nicht die fachlichen Zustände.

### Fachmodule

Beispielsweise:

```text
WindowModule
 ├── WindowConfig
 ├── WindowConfigState
 └── WindowRuntimeState
```

und entsprechend:

```text
GraphicsModule
 ├── GraphicsConfig
 └── GraphicsRuntimeState

InputModule
 ├── InputConfig
 └── InputState
```

Die genaue Aufteilung entscheiden wir pro Modul.

---

# Phase 2 — ConfigModule als Lifecycle-Modul

Dann machen wir dein `ConfigModule` tatsächlich zu dem, was es sein soll.

Sein Lifecycle wird ungefähr:

```text
Build
    ↓
Config
    ↓
Wire
    ↓
Validate
    ↓
Activate
    ↓
Runtime
    ↓
Dispose
```

Dabei bekommt jede Phase eine echte Verantwortung.

Insbesondere:

```text
ConfigModule.Config()
```

bedeutet:

> **Startup-Konfiguration vorbereiten.**

Nicht:

> Window konfigurieren.

Das macht anschließend:

```text
WindowModule.Config()
```

---

# Phase 3 — Configuration State ohne God Class

Hier kommt deine wichtige Änderung.

Wir bauen **keinen**

```csharp
ConfigurationState
```

der plötzlich enthält:

```text
Window
Graphics
Input
Audio
Physics
Renderer
...
```

Stattdessen beispielsweise:

```text
ConfigModule
    │
    └── Configuration State / Document Representation
              │
              ├── WindowModule → WindowConfigState
              ├── GraphicsModule → GraphicsConfigState
              └── InputModule → InputConfigState
```

Das bedeutet:

**Configuration State ist die gewünschte Konfiguration.**

Der **Runtime State bleibt Eigentum des Moduls.**

Damit können wir später sauber unterscheiden:

```text
Desired State
    ≠
Runtime State
```

Das ist für Hot Reload extrem wichtig.

---

# Phase 4 — Window als Referenzimplementierung

Window wird unser erster vollständiger Testfall.

Nicht sofort Graphics und Input.

Wir implementieren einmal komplett:

### Startup

```text
Window.toml
    ↓
ConfigModule
    ↓
WindowConfigState
    ↓
WindowModule.Config()
    ↓
Window Runtime
```

### Hot Reload

```text
Window.toml geändert
    ↓
Core HotReload
    ↓
ConfigModule
    ↓
WindowConfigState
    ↓
WindowModule
    ↓
WindowTransition
    ↓
Runtime State
```

### Runtime → Persistence

```text
F11
    ↓
WindowTransition
    ↓
SUCCESS
    ↓
WindowRuntimeState
    ↓
WindowConfigState
    ↓
ConfigModule
    ↓
Window.toml
```

Und bei:

```text
FAILURE
```

passiert **kein falscher State-Commit**.

Also:

```text
Desired State
     │
     ▼
Apply
     │
 ┌───┴────┐
 ▼        ▼
SUCCESS  FAILURE
 │        │
 ▼        ▼
Commit   kein Commit
 │
 ▼
Persist
```

Und der Logger meldet natürlich:

```text
Window configuration applied successfully
```

oder:

```text
Failed to apply window configuration
```

inklusive sinnvoller Ursache.

---

# Phase 5 — Core Hot Reload anschließen

Erst wenn Window ohne Hot Reload sauber funktioniert:

```text
ResourceWatcher
       ↓
ResourceChangeStabilizer
       ↓
StableResourceChange
       ↓
ConfigModule
```

**Core bleibt komplett generisch.**

Kein:

```csharp
WindowConfigChanged
```

im Core.

---

# Phase 6 — Runtime → Configuration

Danach bauen wir die Gegenrichtung:

```text
Window
  ↓
successful runtime change
  ↓
WindowConfigState
  ↓
ConfigModule
  ↓
Persistence
```

Hier müssen wir besonders sauber mit **Success/Failure** arbeiten.

Eine fehlgeschlagene Runtime-Änderung darf niemals einfach die Datei überschreiben.

---

# Phase 7 — Configuration Policy pro Modul

Jetzt können wir endlich sauber differenzieren:

```text
Window
 ├── Runtime configurable
 ├── Startup only
 └── Restart required

Graphics
 ├── Runtime configurable
 ├── Startup only
 └── Restart required

Input
 ├── Runtime configurable
 ├── Startup only
 └── Restart required
```

Das entscheidet **jedes Modul selbst**.

Nicht `ConfigModule`.

---

# Phase 8 — Graphics und Input migrieren

Erst jetzt nehmen wir:

```text
GraphicsModule
InputModule
```

und entfernen deren alte Configuration-Pfade.

Dein gepostetes `InputModule` ist dafür ein sehr guter Ausgangspunkt.

Aktuell haben wir beispielsweise:

```csharp
private readonly ConfigurationData? engineConfiguration;
private ConfigurationData? configuredEngineConfiguration;
```

und:

```csharp
configuredEngineConfiguration.TryGet(...)
```

Das ist genau einer der Pfade, die wir später ersetzen wollen.

Dann wird daraus konzeptionell:

```text
InputModule.Config()
    ↓
Configuration State
    ↓
InputConfig
    ↓
InputConfigState
```

ohne dass Input wissen muss, ob die Daten ursprünglich aus TOML, JSON oder irgendeinem anderen Format kommen.

---

# Phase 9 — Legacy entfernen

Erst wenn alles funktioniert:

```text
ConfigurationData
alte Mapper
alte Settings-Pipelines
alte Reload-Koordinatoren
doppelte Config-Typen
alte Persistence-Pfade
```

werden entfernt.

Nicht vorher.

---

# Phase 10 — Vollständiger Configuration-Test

Am Ende testen wir den gesamten Kreislauf:

```text
             ┌───────────────┐
             │   Window.toml │
             └───────┬───────┘
                     │
                     ▼
              ┌────────────┐
              │ ConfigModule│
              └──────┬─────┘
                     ▼
            ┌──────────────────┐
            │ WindowConfigState│
            └────────┬─────────┘
                     ▼
              WindowModule
                     │
                     ▼
              Window Runtime
                     │
                F11 / UI
                     │
                     ▼
              WindowTransition
                     │
                 SUCCESS
                     │
                     ▼
            WindowConfigState
                     │
                     ▼
              ConfigModule
                     │
                     ▼
                Window.toml
```

Und separat:

```text
Window.toml
    ↓
External modification
    ↓
Core HotReload
    ↓
ConfigModule
    ↓
WindowConfigState
    ↓
WindowModule
    ↓
WindowTransition
```

Damit haben wir tatsächlich **deine drei ursprünglichen Ziele**, ohne sie künstlich zu einem System zu verschmelzen:

1. **Startup Configuration**
    
2. **External Hot Reload**
    
3. **Runtime → persistent Configuration**
    

Und genau das würde ich jetzt als unsere **Architecture 4.x Configuration-Philosophie** festhalten.

Der nächste sinnvolle Schritt ist deshalb **Phase 0**: erst die Dependency-Korrektur und eine saubere Bestandsaufnahme, danach gehen wir in Phase 1. So verhindern wir, dass OpenCode wieder anfängt, einen zentralen `ConfigState`-God-Manager zu bauen.