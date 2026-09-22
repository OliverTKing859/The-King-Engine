
# Configuration System – Zielarchitektur

## 1. Ziel

Das bestehende Configuration-System wird architektonisch neu bewertet und von unnötiger Komplexität befreit.

Die neue Architektur soll klar zwischen:

- Configuration
    
- Settings
    
- Module
    
- Configuration-System
    
- Infrastructure
    
- Text-/Dateiformaten
    
- Hot Reload
    
- Game
    

trennen.

Bestehende Klassen werden **nicht automatisch übernommen**. Jede bestehende Abstraktion muss gegen diese Zielarchitektur geprüft werden.

---

# 2. Config vs. Settings

## Config

`Config` beschreibt die initiale bzw. strukturelle Konfiguration eines Systems.

Config wird beim Aufbau/Start des Systems verwendet und ist danach grundsätzlich nicht als Runtime-Einstellung gedacht.

Beispiele:

```text
WindowConfig
├── Title
└── weitere initiale/statische Window-Konfiguration
```

Der Window-Titel gehört beispielsweise zu `WindowConfig`, weil er keine typische Runtime-Einstellung ist.

Das Window-Modul darf zusätzlich einen eigenen hardcodierten Fallback-Titel besitzen, falls keine gültige Konfiguration vorhanden ist oder ein Debug-Fallback benötigt wird.

Beispiel:

```text
Window
└── Default/Fallback Title = "Game"
```

Dieser Fallback gehört ausschließlich zum Window-Modul.

---

## Settings

`Settings` repräsentieren veränderbare Runtime-Einstellungen.

Sie können:

- beim Start geladen werden
    
- während der Laufzeit verändert werden
    
- über ein UI verändert werden
    
- über Hot Reload aktualisiert werden
    
- erneut gespeichert werden
    

Beispiele:

```text
WindowSettings
├── WindowMode
├── Width
├── Height
└── Resizable
```

`VSync` gehört nicht zu `WindowSettings`, sondern zu:

```text
GraphicsSettings
└── VSync
```

Die Zuordnung erfolgt nach fachlicher Verantwortung des jeweiligen Moduls.

---

# 3. Jedes Modul besitzt seine eigenen Configs und Settings

Configuration-Definitionen gehören nicht zentral in das Configuration-Modul.

Beispiel:

```text
TKE.Modules.Window
└── Options
    ├── WindowConfig
    └── WindowSettings
```

```text
TKE.Modules.Input
└── Options
    ├── InputConfig
    └── InputSettings
```

```text
TKE.Modules.Graphics
└── Options
    ├── GraphicsConfig
    └── GraphicsSettings
```

Weitere Module verfahren genauso.

Das jeweilige Modul definiert selbst:

- welche Config es besitzt
    
- welche Settings es besitzt
    
- welche Werte gültig sind
    
- wie diese Werte auf das Modul angewendet werden
    

Das Configuration-System kennt keine fachlichen Details wie `WindowMode`, `VSync`, `EnableMouse` usw.

---

# 4. Configuration Module

Das zentrale Configuration-System befindet sich unter:

```text
TKE.Modules.Configuration
```

Zielstruktur:

```text
TKE.Modules.Configuration
├── ConfigModule
├── ConfigManager
├── ConfigRegistry
├── ConfigState
└── ConfigFacade
```

## ConfigModule

Der Orchestrator des Configuration-Systems.

Er ist für den Lifecycle des Configuration-Systems verantwortlich.

Das Configuration-System ist gleichzeitig ein Sonderfall innerhalb des allgemeinen Engine-Lifecycles, da es die Configuration der anderen Module verarbeitet.

---

## ConfigManager

Verantwortlich für die Verwaltung und Lifecycle-nahe Verarbeitung des Configuration-Systems.

Er soll nicht die fachliche Verantwortung der einzelnen Module übernehmen.

---

## ConfigRegistry

Verwaltet registrierte Configuration-/Settings-Definitionen bzw. die vom Configuration-System benötigten Registrierungen.

Die Registry darf keine Window-, Input-, Graphics- oder andere fachliche Logik enthalten.

---

## ConfigState

Besitzt den aktuellen Zustand des Configuration-Systems.

Der State ist für Zustandsdaten verantwortlich und nicht für Lifecycle-Orchestrierung oder Dateiformate.

---

## ConfigFacade

Öffentliche Schnittstelle zwischen Engine und Game.

Das Game greift ausschließlich über die vorgesehene öffentliche API auf Configuration-Funktionalität zu.

Die öffentliche Grenze läuft über:

```text
TKE.API
└── IConfig
```

---

# 5. TKE.API

Die öffentliche API bleibt minimal.

```text
TKE.API
└── IConfig
```

`TKE.API` soll keine TOML-, JSON-, YAML- oder sonstigen Formatdetails kennen.

Ebenso sollen keine Infrastructure-Implementierungsdetails nach außen gelangen.

---

# 6. Infrastructure

Infrastructure ist der Übersetzer zwischen Engine und externen technischen Systemen.

Sie soll insbesondere dafür sorgen, dass die Engine nicht direkt von konkreten Dateiformaten oder Dateisystemdetails abhängig ist.

Zielstruktur:

```text
TKE.Infrastructure
└── Text
    ├── Configuration
    │   ├── IConfigurationParser
    │   ├── IConfigurationWriter
    │   ├── ConfigurationDocument
    │   └── ConfigurationValue
    │
    └── Formats
        ├── TOML
        │   ├── TomlConfigurationParser
        │   └── TomlConfigurationWriter
        │
        ├── JSON
        │   ├── JsonConfigurationParser
        │   └── JsonConfigurationWriter
        │
        ├── YAML
        │   ├── YamlConfigurationParser
        │   └── YamlConfigurationWriter
        │
        └── weitere Textformate
```

Die genaue Namespace-/Ordnerstruktur darf während der Analyse noch angepasst werden.

Wichtig ist die Verantwortungsgrenze:

```text
Configuration System
        │
        │ abstrahiert
        ▼
IConfigurationParser
IConfigurationWriter
        │
        ▼
Infrastructure
        │
        ├── TOML
        ├── JSON
        ├── YAML
        └── weitere Formate
```

Das Configuration-System darf nicht von TOML abhängig sein.

---

# 7. Textformate

TOML ist lediglich ein unterstütztes Format.

Das System soll grundsätzlich erweiterbar sein für beispielsweise:

```text
TOML
JSON
YAML
weitere Textformate
```

Ein konkretes Format darf nur seine eigene Parser-/Writer-Implementierung kennen.

Beispiel:

```text
IConfigurationParser
        ▲
        │
TomlConfigurationParser
```

und:

```text
IConfigurationParser
        ▲
        │
JsonConfigurationParser
```

Die Configuration-Schicht arbeitet ausschließlich mit den Abstraktionen.

---

# 8. ConfigurationDocument und ConfigurationValue

Die Format-Implementierungen sollen externe Textformate in eine neutrale interne Repräsentation übersetzen.

Beispiel:

```text
TOML
 ↓
TomlConfigurationParser
 ↓
ConfigurationDocument
 ↓
ConfigurationValue
```

und beim Schreiben:

```text
ConfigurationDocument
 ↓
TomlConfigurationWriter
 ↓
TOML
```

Dadurch muss das Configuration-System nicht wissen, wie TOML, JSON oder YAML syntaktisch aufgebaut sind.

---

# 9. Engine.toml und Game.toml

Für die erste Implementierung bleiben zwei Dateien bestehen:

```text
Engine.toml
Game.toml
```

Die Trennung basiert auf Ownership.

## Engine.toml

Enthält Configuration/Settings, die von der Engine bzw. ihren Modulen angeboten werden.

Beispiele:

```text
Window
Input
Graphics
Camera
...
```

## Game.toml

Enthält spielindividuelle Configuration/Settings.

Ein Game kann beispielsweise andere Defaultwerte verwenden als ein anderes Game.

Die Engine darf daher keine game-spezifischen Werte hardcoden.

Beispiel:

```text
CyA
└── VSync = true

anderes Game
└── VSync = false
```

Die Engine stellt die Einstellung bereit; das jeweilige Game entscheidet über seine konkrete Konfiguration.

Eine spätere Aufteilung in mehrere Dateien wie:

```text
Window.toml
Input.toml
Camera.toml
Chunk.toml
...
```

ist möglich, aber zunächst nicht erforderlich.

Für die erste Neuimplementierung bleiben `Engine.toml` und `Game.toml` bestehen.

---

# 10. Hot Reload

Hot Reload gehört nicht zum Configuration-Modul.

Es ist ein Core-System:

```text
TKE.Core
└── HotReload
```

Hot Reload besitzt ausschließlich die Verantwortung, Änderungen an externen Ressourcen zu erkennen und entsprechende Reload-Vorgänge auszulösen.

Configuration ist lediglich ein möglicher Consumer von Hot Reload.

Beispiel:

```text
File changed
     ↓
Hot Reload
     ↓
Change stabilized
     ↓
Configuration reload
     ↓
Settings updated
     ↓
betroffene Module wenden Änderungen an
```

Dadurch kann Hot Reload später auch für andere Systeme verwendet werden:

```text
Configuration
Shaders
Assets
Localization
...
```

---

# 11. Module Lifecycle

Die Module besitzen weiterhin ihren normalen Lifecycle:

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

Configuration ist hierbei ein Sonderfall, weil das Configuration-System selbst die Konfiguration anderer Module verarbeitet.

Die konkrete Lösung für diesen Sonderfall soll während der Architekturprüfung festgelegt werden.

Es sollen keine zusätzlichen komplexen Router-/Coordinator-Konstruktionen eingeführt werden, solange deren Verantwortung nicht eindeutig notwendig ist.

---

# 12. Grundprinzip

Die wichtigste Regel des neuen Systems lautet:

> Das Configuration-System verwaltet Configuration. Es definiert nicht die Configuration der einzelnen Module.

Daraus folgt:

```text
Window → definiert WindowConfig / WindowSettings
Input → definiert InputConfig / InputSettings
Graphics → definiert GraphicsConfig / GraphicsSettings
Camera → definiert CameraConfig / CameraSettings
...
```

Das Configuration-System sammelt und verarbeitet diese Definitionen.

Infrastructure kümmert sich um externe Datenquellen und Formate.

Hot Reload kümmert sich um Änderungen externer Ressourcen.

Game entscheidet über seine konkrete Konfiguration.

Die Engine stellt die verfügbaren Configuration-/Settings-Möglichkeiten bereit.

---

# 13. Umgang mit bestehendem Code

Der vorhandene Configuration-Code darf nicht als Zielarchitektur betrachtet werden.

Insbesondere Klassen wie:

```text
RuntimeSettingsDiffCalculator
SettingsChange
SettingsDiff
EngineSettingsMapper
MappedEngineSettings
RuntimePersistenceState
SettingsReloadPolicy
SettingsReloadPolicyResolver
RuntimeSettingsSnapshot
SettingsReloadCoordinator
SettingsRecreateRouter
RuntimeSettingsApplyRouter
...
```

müssen einzeln analysiert werden.

Für jede bestehende Klasse ist zu prüfen:

1. Welche konkrete Verantwortung besitzt sie?
    
2. Wird sie tatsächlich benötigt?
    
3. Gehört diese Verantwortung zur neuen Architektur?
    
4. Gehört sie zu Configuration, Core, Infrastructure oder einem Modul?
    
5. Kann sie mit einer anderen Klasse zusammengelegt werden?
    
6. Kann sie vollständig entfernt werden?
    
7. Entsteht durch ihre Entfernung ein tatsächliches fehlendes Verhalten?
    

Es darf nicht davon ausgegangen werden, dass eine bestehende Abstraktion notwendig ist, nur weil sie bereits implementiert wurde.

---

# 14. Ziel

Das Endergebnis soll ein Configuration-System sein, das:

- verständlich ist
    
- klare Verantwortlichkeiten besitzt
    
- Module nicht unnötig koppelt
    
- keine Formatabhängigkeit in der Engine besitzt
    
- TOML/JSON/YAML/etc. austauschbar unterstützt
    
- Config und Settings sauber unterscheidet
    
- Engine- und Game-Ownership trennt
    
- Hot Reload nicht mit Configuration vermischt
    
- Runtime-Settings unterstützen kann
    
- vollständig serialisierbar/deserialisierbar ist
    
- neue Module ohne Änderungen am Configuration-Kern aufnehmen kann
    
- keine unnötigen Mapper, Router, Snapshots oder Coordinator-Abstraktionen besitzt
    

Der bestehende Code soll gegen dieses Zielbild analysiert werden, bevor Implementierungen gelöscht oder neu geschrieben werden.