
Ja. Dann machen wir daraus einen **kontrollierten Neuaufbau in Phasen**, statt OpenCode mit einem riesigen „refactor everything“-Prompt auf das System loszulassen.

Und ich würde bewusst **nicht sofort Dateien löschen**. Erst neue Zielstruktur herstellen, dann Migration, dann Altlasten entfernen, dann Tests/Validierung.

## Gesamtplan

```text
PHASE 0
Bestandsanalyse / Baseline
        ↓
PHASE 1
Configuration-Zielarchitektur + Verantwortungsgrenzen
        ↓
PHASE 2
Neues neutrales Configuration-Datenmodell
        ↓
PHASE 3
Text-/Format-Abstraktion
        ↓
PHASE 4
Configuration Module
        ↓
PHASE 5
Module Config / Settings
        ↓
PHASE 6
Engine.toml / Game.toml
        ↓
PHASE 7
Configuration Lifecycle
        ↓
PHASE 8
Runtime Settings
        ↓
PHASE 9
Hot Reload → Core
        ↓
PHASE 10
Persistence / Writing
        ↓
PHASE 11
API / Game Integration
        ↓
PHASE 12
Migration abschließen
        ↓
PHASE 13
Altes Configuration-System vollständig entfernen
        ↓
PHASE 14
Tests / Architekturprüfung / Dokumentation
```

Aber ich würde noch eine wichtige Regel hinzufügen:

> **Jede Phase muss nach Abschluss kompilieren und die bis dahin bestehende Funktionalität erhalten, sofern die Phase nicht ausdrücklich eine Verhaltensänderung vorsieht.**

---

# Phase 0 – Baseline

**Ziel:** Das bestehende System ist analysiert und wir haben einen sicheren Ausgangspunkt.

OpenCode soll:

- Build durchführen
    
- Tests durchführen
    
- aktuelle Configuration-Funktionalität dokumentieren
    
- aktuelle Dateien/Abhängigkeiten feststellen
    
- keine Architekturänderung durchführen
    

Das ist unsere Referenz.

---

# Phase 1 – Architektur-Fundament

Hier wird noch **keine komplette Funktionalität migriert**.

OpenCode bekommt unser Zielmodell:

```text
TKE.API
└── IConfig

TKE.Modules.Configuration
├── ConfigModule
├── ConfigManager
├── ConfigRegistry
├── ConfigState
└── ConfigFacade

Module
└── Options
    ├── XxxConfig
    └── XxxSettings

TKE.Infrastructure
└── Text
    ├── Configuration
    └── Formats

TKE.Core
└── HotReload
```

Ziel:

**Namespaces, Verantwortungsgrenzen und Abhängigkeiten sauber festlegen.**

Noch keine große Migration.

---

# Phase 2 – Neutrales Configuration-Datenmodell

Jetzt bauen wir die Grundlage:

```text
ConfigurationDocument
ConfigurationValue
IConfigurationParser
IConfigurationWriter
```

Das muss vollständig **formatneutral** sein.

Noch kein TOML-Spezialwissen im Configuration-Kern.

Ziel:

```text
External Format
      ↓
Parser
      ↓
ConfigurationDocument
      ↓
Configuration System
```

---

# Phase 3 – Textformat-System

Jetzt kommt Infrastructure.

```text
TKE.Infrastructure.Text
├── Configuration
└── Formats
```

Dann beispielsweise:

```text
TOML
JSON
YAML
```

wobei wir nicht zwangsläufig sofort alle drei implementieren müssen.

**TOML ist zunächst das reale Format**, aber die Architektur darf nicht TOML-abhängig sein.

Ziel:

```text
TomlConfigurationParser
        ↓
ConfigurationDocument
```

und:

```text
ConfigurationDocument
        ↓
TomlConfigurationWriter
```

---

# Phase 4 – Neues Configuration Module

Jetzt bauen wir den eigentlichen Kern:

```text
ConfigModule
ConfigManager
ConfigRegistry
ConfigState
ConfigFacade
```

Hier definieren wir:

- Registrierung
    
- Zugriff
    
- State
    
- Lifecycle
    
- öffentliche Fassade
    

Noch keine wilde Runtime-Reload-Logik.

Der Kern soll erstmal **Configuration verwalten können**.

---

# Phase 5 – Module bekommen ihre eigenen Options

Jetzt wird die Verantwortung aus dem alten zentralen System in die jeweiligen Module gezogen.

Beispielsweise:

```text
Window
└── Options
    ├── WindowConfig
    └── WindowSettings
```

```text
Input
└── Options
    ├── InputConfig
    └── InputSettings
```

```text
Graphics
└── Options
    ├── GraphicsConfig
    └── GraphicsSettings
```

Hier entscheiden wir für jede existierende Einstellung:

> Gehört das wirklich zu diesem Modul?

Das ist eine wichtige Phase.

---

# Phase 6 – Engine.toml / Game.toml

Jetzt verbinden wir das neue System mit echten Dateien.

```text
Engine.toml
Game.toml
```

Datenfluss:

```text
File
 ↓
Infrastructure
 ↓
Parser
 ↓
ConfigurationDocument
 ↓
Configuration Module
 ↓
Module Config/Settings
```

Dabei wird auch festgelegt:

- Ownership
    
- Lade-Reihenfolge
    
- Zusammenführung
    
- Überschreibung
    
- Defaults
    
- fehlende Werte
    

---

# Phase 7 – Configuration Lifecycle

Jetzt integrieren wir das Ganze sauber in:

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
```

Dabei wird der Configuration-Sonderfall sauber gelöst.

Besonders wichtig:

**Keine neuen Router/Coordinator-Abstraktionen erfinden, nur um den Lifecycle irgendwie zusammenzukleben.**

---

# Phase 8 – Runtime Settings

Erst jetzt kümmern wir uns um:

```text
Settings
```

und deren Runtime-Veränderung.

Wir definieren:

```text
Startup Settings
       ↓
Runtime Settings
       ↓
Change
       ↓
Apply
```

Dann prüfen wir, welche Teile des alten Systems dafür tatsächlich notwendig sind:

```text
SettingsDiff
Snapshot
State
Apply
Recreate
```

Hier wird sich wahrscheinlich ein großer Teil des bisherigen Icebergs als unnötig herausstellen.

---

# Phase 9 – Hot Reload in Core

Jetzt kommt der zweite Eisberg. 😄

Hot Reload wird aus Configuration herausgelöst.

```text
TKE.Core
└── HotReload
```

Ziel:

```text
File changed
     ↓
HotReload
     ↓
Stabilized
     ↓
Resource reload
```

Configuration ist nur ein Consumer.

Damit kann später dasselbe System beispielsweise auch:

```text
Shader
Asset
Localization
Configuration
```

reloaden.

---

# Phase 10 – Persistence / Writing

Jetzt bauen wir den Rückweg:

```text
Settings
 ↓
ConfigurationDocument
 ↓
Writer
 ↓
Engine.toml / Game.toml
```

Dabei prüfen wir die bisherigen:

```text
SettingsWriter
RuntimePersistenceState
SettingsWriteOriginTracker
```

Sehr wahrscheinlich wird hier einiges vereinfacht.

---

# Phase 11 – API / Game Integration

Jetzt wird die öffentliche Grenze sauber:

```text
Game
 ↓
TKE.API
 ↓
IConfig
 ↓
ConfigFacade
 ↓
Configuration
```

Das Game darf nicht plötzlich:

```text
TomlConfigurationParser
ConfigurationDocument
SettingsWatcher
```

kennen.

Die öffentliche API bleibt sauber.

---

# Phase 12 – Migration abschließen

Jetzt wird der alte Code Stück für Stück auf das neue System umgestellt.

Hier darf OpenCode gezielt alte Klassen ersetzen.

Zum Beispiel:

```text
Old Mapper
→ New Module Options

Old Loader
→ New Configuration Loader

Old RuntimeSettingsFacade
→ New Settings API
```

Dabei wird jede Migration einzeln nachvollzogen.

---

# Phase 13 – Iceberg entfernen

**Erst jetzt löschen wir den alten Ballast.**

Zum Beispiel möglicherweise:

```text
RuntimeSettingsDiffCalculator
SettingsReloadPolicyResolver
SettingsRecreateRouter
SettingsReloadCoordinator
MappedEngineSettings
RuntimePersistenceState
...
```

Aber nur, wenn Phase 12 gezeigt hat, dass sie nicht mehr benötigt werden.

Regel:

> Nicht „alte Klasse sieht unnötig aus → löschen“, sondern „keine Verantwortung mehr → löschen“.

Danach:

- ungenutzte Interfaces entfernen
    
- alte Namespaces entfernen
    
- alte Abhängigkeiten entfernen
    
- tote Dateien entfernen
    
- doppelte Systeme entfernen
    

---

# Phase 14 – Abschlussprüfung

Zum Schluss:

### Funktional

- Build
    
- Tests
    
- Configuration laden
    
- Configuration schreiben
    
- Engine.toml
    
- Game.toml
    
- Settings
    
- Runtime Änderungen
    
- Hot Reload
    
- Fehlerfälle
    

### Architektur

Prüfen:

```text
API
 ↓
Modules
 ↓
Core / Infrastructure
```

und insbesondere:

- keine unerlaubten Abhängigkeiten
    
- keine TOML-Abhängigkeit im Configuration-Kern
    
- kein Hot Reload im Configuration-Modul
    
- keine Window-/Input-/Graphics-Fachlogik im Configuration-Kern
    
- keine Game-Abhängigkeit in Engine-Konfiguration
    
- keine alten Router-/Coordinator-Reste
    

### Dokumentation

Danach dokumentieren wir die **tatsächliche finale Architektur**, nicht die alte.

---

## Und genau so machen wir es ab jetzt

Du musst mir **nicht jedes Mal alles neu erklären**.

Du sagst beispielsweise einfach:

> **„Phase 3“**

Dann nehme ich den gesamten Plan und schreibe dir daraus den **fertigen OpenCode-Prompt für genau diese Phase**.

Der Prompt enthält dann:

- Kontext
    
- Ziel dieser Phase
    
- erlaubte Änderungen
    
- ausdrücklich nicht erlaubte Änderungen
    
- konkrete technische Anforderungen
    
- Abhängigkeiten
    
- Abschlusskriterien
    
- Tests/Build
    
- Regeln für OpenCode
    

Und wichtig: **Wir gehen Phase für Phase.** Wenn OpenCode bei einer Phase etwas Unerwartetes findet, können wir den Plan anpassen, bevor die nächste Phase beginnt.