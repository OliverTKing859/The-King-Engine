Ja. Ich würde die Phasen jetzt **einmal komplett neu schneiden**, bevor wir OpenCode den nächsten Auftrag geben.

Der entscheidende Unterschied ist: **Configuration darf erst anfangen, wenn Architecture 4.0 und der Engine-Lifecycle wieder eine belastbare Basis bilden.**

Ich würde daraus folgende Roadmap machen:

---

# Neue Phase 0 — Architecture 4.0 Baseline wiederherstellen

**Ziel:** Die Engine wird wieder auf einen konsistenten, kompilierbaren Architekturstand gebracht.

Noch **kein Configuration-Refactoring**.

### Aufgaben

1. **Projektabhängigkeiten prüfen**
    
    - `TKE.API`
        
    - `TKE.Composition`
        
    - `TKE.Core`
        
    - `TKE.Graphics`
        
    - `TKE.Internal`
        
    - `TKE.Modules`
        
    - `TKE.Infrastructure`
        
    - `TKE.Root`
        
2. **Verbotene API-Referenzen entfernen**
    
    Insbesondere:
    
    ```text
    Composition → API
    Core → API
    Graphics → API
    Internal → API
    ```
    
    sofern diese nach der aktuellen Architecture-4.0-Regel nicht zulässig sind.
    
    **Nicht einfach die `.csproj`-Referenz wieder hinzufügen.**
    
3. **Ownership aller betroffenen Typen klären**
    
    Beispielsweise:
    
    ```text
    WindowId
    WindowMode
    IWindow
    IWindowContext
    
    KeyCode
    MouseButton
    GamepadButton
    GamepadAxis
    CursorMode
    ...
    ```
    
    Für jeden Typ:
    
    ```text
    Wer besitzt ihn?
    Wer darf ihn referenzieren?
    Ist er wirklich API?
    Ist er ein interner Contract?
    Ist er Modul-spezifisch?
    ```
    
4. **Source-Code auf die korrekte Ownership umstellen**
    
5. **Root-Baseline reparieren**
    
    Insbesondere:
    
    ```text
    TKingEngine.cs
    EngineBootstrap.cs
    ```
    
    und die dort fehlenden bzw. inkonsistenten:
    
    ```text
    composition
    runtimeBuilder
    loop
    saveEngineSettings
    Build(...)
    ```
    
6. **Aktiven Modulregistrierungsablauf wiederherstellen**
    
    Die Engine muss wieder eindeutig wissen:
    
    ```text
    Bootstrap
        ↓
    Composition
        ↓
    Module Registration
        ↓
    Lifecycle
        ↓
    Runtime
    ```
    
7. **Legacy-Code identifizieren**
    
    Aber:
    
    > Legacy zunächst nur dokumentieren bzw. markieren, nicht blind entfernen.
    
8. **Vollständigen Build wiederherstellen**
    
    Ziel:
    
    ```text
    dotnet build The-King-Engine.sln --no-restore
    ```
    
    → **SUCCESS**
    

### Harte Grenze

```text
Phase 0 darf NICHT:
- ConfigModule implementieren
- ConfigState umbauen
- Configuration-Lifecycle implementieren
- neue Config-Abhängigkeiten erzeugen
- API-Referenzen wieder hinzufügen
```

---

# Phase 1 — Architecture 4.0 Baseline validieren

Hier machen wir **keinen großen Umbau mehr**, sondern prüfen, ob Phase 0 tatsächlich das richtige Fundament hergestellt hat.

OpenCode soll die aktuelle Architektur gegen unsere Regeln prüfen:

```text
TKE.API
    ↓
öffentliche Contracts / Boundary Data

TKE.Composition
    ↓
Composition / Lifecycle-Orchestrierung

TKE.Core
    ↓
Engine-Kern

TKE.Graphics
    ↓
Graphics-System

TKE.Internal
    ↓
interne Contracts / Implementierungsdetails

TKE.Modules
    ↓
fachliche Module

TKE.Infrastructure
    ↓
externe/platformabhängige Implementierungen

TKE.Root
    ↓
Composition Root
```

Dabei besonders:

- Dependency Direction
    
- Ownership
    
- Visibility
    
- `internal` vs. `public`
    
- Modulgrenzen
    
- Composition Root
    
- Lifecycle-Verantwortung
    

### Ergebnis

Nicht zwingend mehr Code.

Sondern eine **bestätigte Baseline**, auf der wir weiterarbeiten können.

---

# Phase 2 — Configuration-Verantwortungen definieren

**Jetzt** kommen wir wieder zu unserem ursprünglichen Configuration-Thema.

Noch kein großer Refactor.

Wir untersuchen:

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

und beantworten verbindlich:

```text
Wer liest?
Wer schreibt?
Wer besitzt State?
Wer beobachtet?
Wer darf mutieren?
Wer darf persistieren?
Wer orchestriert?
```

Dabei gilt unsere neue Grundregel:

```text
ConfigModule
    │
    │ orchestriert
    ▼
Configuration Infrastructure
    │
    ├── WindowModule
    ├── GraphicsModule
    ├── InputModule
    └── ...
```

Nicht:

```text
ConfigState
    ├── WindowState
    ├── GraphicsState
    ├── InputState
    └── ...
```

---

# Phase 3 — Modul-Konfigurationsmodell

Jetzt definieren wir die **fachlichen Zustände innerhalb der jeweiligen Module**.

Beispiel:

```text
WindowModule
├── WindowConfig
├── WindowConfigState
└── WindowRuntimeState
```

und beispielsweise:

```text
GraphicsModule
├── GraphicsConfig
└── GraphicsRuntimeState
```

```text
InputModule
├── InputConfig
└── InputState
```

Dabei entscheiden wir **pro Modul**, welche Zustände tatsächlich benötigt werden.

Wichtig:

> Nicht jedes Modul braucht zwangsläufig `ConfigState`.

---

# Phase 4 — ConfigModule als Lifecycle-Modul

Jetzt wird tatsächlich implementiert.

Das Modul folgt der etablierten Engine-Philosophie:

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

Dabei:

### `ConfigModule.Build()`

Baut die Configuration-Infrastruktur.

### `ConfigModule.Config()`

Bereitet die Startup-Konfiguration vor.

**Nicht:**

```text
Window konfigurieren
Graphics konfigurieren
Input konfigurieren
```

Das machen die jeweiligen Module.

### `ConfigModule.Wire()`

Verbindet die Configuration-Infrastruktur mit den benötigten Modulen/Services.

### `ConfigModule.Validate()`

Überprüft die Configuration-Infrastruktur.

### `ConfigModule.Activate()`

Aktiviert die tatsächliche Configuration-Verarbeitung.

### `ConfigModule.Runtime()`

Registriert Runtime-Verhalten, insbesondere später HotReload.

---

# Phase 5 — Fachmodule an Configuration anbinden

Jetzt kommen beispielsweise:

```text
WindowModule.Config()
GraphicsModule.Config()
InputModule.Config()
```

Das entspricht exakt deiner `InputModule`-Philosophie.

Beispiel:

```text
ConfigModule
     │
     │ liefert Configuration
     ▼
WindowModule.Config()
     │
     ▼
WindowConfig
     │
     ▼
WindowConfigState
```

Das Modul entscheidet selbst, **wie seine Konfiguration in seinen Runtime-Zustand überführt wird.**

---

# Phase 6 — Persistence: Lesen und Schreiben

Jetzt implementieren wir die eigentliche Pipeline:

```text
FILE
 │
 ▼
Infrastructure
 │
 ▼
Parser / Translator
 │
 ▼
ConfigurationDocument
 │
 ▼
ConfigModule
 │
 ▼
Fachmodul
```

Und zurück:

```text
Fachmodul
 │
 ▼
Configuration State
 │
 ▼
ConfigModule
 │
 ▼
ConfigurationDocument
 │
 ▼
Writer / Translator
 │
 ▼
FILE
```

Dabei bleibt deine wichtige Trennung bestehen:

> **TKE.Infrastructure stellt die technischen Übersetzer bereit.**

Also beispielsweise TOML-Unterstützung.

Das fachliche Lesen/Schreiben bzw. die Configuration-Logik bleibt im Configuration-System und den Modulen.

---

# Phase 7 — Configuration State ↔ Runtime State

Jetzt kommt der interessante Teil deiner Architektur:

```text
Configuration State
        │
        ▼
   Fachmodul
        │
        ▼
 Runtime State
```

Wenn eine Änderung erfolgreich angewendet wurde:

```text
Runtime State
      │
      │ successful change
      ▼
Configuration State
```

Damit haben wir bewusst zwei Richtungen.

Und **nicht jede Runtime-Änderung muss automatisch persistiert werden**.

Das müssen wir pro Configuration-Property definieren.

---

# Phase 8 — Success / Failure / Logging

Das würde ich ebenfalls als eigene Phase behalten.

Jede Konfigurationsoperation bekommt einen eindeutigen Ausgang:

```text
Configuration Operation
        │
     ┌──┴──┐
     ▼     ▼
 SUCCESS  FAILURE
     │       │
     │       └── Logger → Error/Warning
     │
     └── State aktualisieren
```

Beispielsweise:

```text
Config Change Requested
        ↓
Validate
        ↓
Apply
        ↓
   ┌────┴────┐
   │         │
Success    Failure
   │         │
   ▼         ▼
State      Logger
Update     Error
```

Damit verschwindet dieses gefährliche:

```text
"irgendwie wurde die Config übernommen"
```

---

# Phase 9 — Hot Reload

Erst **jetzt**.

Denn HotReload braucht alles darunter:

```text
Core HotReload
      │
      │ detects external change
      ▼
ConfigModule
      │
      ▼
Configuration Pipeline
      │
      ▼
Fachmodul
      │
      ▼
Runtime State
```

Und bei Fehler:

```text
File changed
    ↓
Parse
    ↓
Validation
    ↓
Apply
    ↓
FAIL
    ↓
Runtime bleibt stabil
    ↓
Logger meldet Fehler
```

---

# Phase 10 — Persistenz / Save Pipeline

Zum Schluss:

```text
Runtime State
      ↓
Configuration State
      ↓
ConfigModule
      ↓
Writer
      ↓
Infrastructure Translator
      ↓
TOML
```

Damit können wir später sauber entscheiden, **wann** gespeichert wird:

- explizit
    
- beim Shutdown
    
- nach erfolgreichem HotReload
    
- nach Benutzeränderung
    
- oder je nach Property/Modul
    

---

## Die neue Gesamtstruktur

Damit haben wir jetzt:

```text
PHASE 0
Architecture 4.0 Baseline reparieren
        ↓
PHASE 1
Architecture Baseline validieren
        ↓
PHASE 2
Configuration-Verantwortungen definieren
        ↓
PHASE 3
Modul-Konfigurationsmodell definieren
        ↓
PHASE 4
ConfigModule Lifecycle implementieren
        ↓
PHASE 5
Fachmodule anbinden
        ↓
PHASE 6
Read / Write / Persistence
        ↓
PHASE 7
Configuration State ↔ Runtime State
        ↓
PHASE 8
Success / Failure / Logging
        ↓
PHASE 9
Hot Reload
        ↓
PHASE 10
Save / Persistence finalisieren
```

**Und ich würde jetzt tatsächlich wieder ganz vorne anfangen: Phase 0.**

Denn ab jetzt ist die Regel glasklar:

> **Kein Configuration-Code, bevor `The-King-Engine.sln` wieder sauber baut und die Architecture-4.0-Abhängigkeitsstruktur bestätigt ist.**

Das ist genau der Auftrag, den wir OpenCode jetzt geben sollten.