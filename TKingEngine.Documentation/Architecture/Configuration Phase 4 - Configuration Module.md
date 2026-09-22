# Configuration Phase 4 - Configuration Module

## Configuration Module

Der neue Kern liegt unter:

```text
TKingEngine.Modules.Configuration
├── ConfigModule
├── ConfigManager
├── ConfigRegistry
├── ConfigState
├── ConfigFacade
└── ConfigRegistration
```

Die Typen sind intern. Nach außen wird ausschließlich `TKE.API.Module.Config.IConfig`
verwendet.

### ConfigModule

`ConfigModule` ist der Lifecycle-Adapter für den Configuration-Kern. Er erzeugt
seine Registry, seinen Manager, seinen State und seine Facade im `Build()`-Schritt
und führt den bestehenden Lifecycle kontrolliert weiter:

```text
Build
→ Config
→ Wire
→ Validate
→ Activate
→ Runtime
→ Dispose
```

Das Modul registriert sich in dieser Phase noch nicht im bestehenden Root-
Composition-Pfad. Dadurch bleibt das alte Configuration-System funktional und
es entsteht keine teilweise parallele Runtime-Komposition.

`ConfigModule` besitzt keine anderen Engine-Module und greift im `Wire()`-Schritt
auf keine Window-, Input- oder Graphics-Abhängigkeit zu.

### ConfigRegistry

Die Registry speichert registrierte Configuration-Einträge. Die Identität ist der
konkrete Configuration-Typ:

```text
typeof(WindowConfig)
typeof(InputConfig)
typeof(GraphicsConfig)
```

Für einen konkreten Typ ist genau ein Eintrag erlaubt. Dadurch werden keine
String-Namen, Modulnamen oder formatabhängigen Schlüssel benötigt.

Die Registry kennt keine fachliche Bedeutung eines Typs.

### ConfigManager

Der Manager stellt die Operationen bereit:

```text
Register<TConfig>
TryGet<TConfig>
Get<TConfig>
Update<TConfig>
Remove<TConfig>
```

Er koordiniert die Registry und aktualisiert den registrierten Eintragszähler im
`ConfigState`. Er lädt keine Dateien, parst keine Formate, validiert keine
fachlichen Werte und führt keine Runtime-Operationen aus.

### ConfigState

`ConfigState` enthält ausschließlich den Zustand des Configuration-Moduls:

```text
Created
Built
Configured
Wired
Validated
Active
Disposed
```

Zusätzlich wird die Anzahl registrierter Configuration-Einträge geführt. Der
State enthält keine Snapshots, Diffs, Persistence-, Reload-, Apply- oder
Modulzustände.

### ConfigFacade

`ConfigFacade` implementiert `IConfig` und stellt derzeit nur typbasierte
Read-only-Abfrage bereit:

```csharp
bool TryGet<TConfig>(out TConfig? configuration)
    where TConfig : class;
```

Registry, Manager und State werden nicht über die öffentliche API exponiert.
Registrierung, Update und Removal bleiben interne Engine-Operationen.

## Data Flow

Der Kernfluss lautet:

```text
Configuration registration
        ↓
ConfigManager
        ↓
ConfigRegistry
        ↓
ConfigRegistration
        ↓
ConfigState count/lifecycle
```

Der kontrollierte Zugriff lautet:

```text
Game / Engine
        ↓
TKE.API.IConfig
        ↓
ConfigFacade
        ↓
ConfigManager
        ↓
ConfigRegistry
```

Die Formatgrenze bleibt getrennt:

```text
TOML
  ↓
TomlConfigurationParser
  ↓
ConfigurationDocument
  ↓
Configuration Module
```

In Phase 4 gibt es noch keine Verkabelung dieses Dokumentflusses mit dem neuen
Manager.

## Lifecycle Integration

Das bestehende `IModule`-System aus `TKE.Composition` wird verwendet. Die
`TKE.Modules`-Assembly referenziert dafür die vorhandenen Lifecycle-Verträge aus
`TKE.Composition`.

Der Configuration-Kern erzeugt keine eigenen Lifecycle-Abstraktionen.

Die Registrierung im `EngineOrchestrator` bleibt bewusst verschoben, weil sie
sonst sofort eine Migration des Root-Composition-Flows und der bestehenden
Configuration-Übergaben erfordern würde.

## API Boundary

```text
IConfig
├── kennt keine TOML-/JSON-/YAML-Typen
├── kennt keinen Parser oder Writer
├── kennt keinen Registry- oder State-Typ
└── erlaubt nur kontrolliertes typbasiertes Lesen
```

Konkrete Configuration-Typen bleiben Eigentum der Module oder des Games. Das
Configuration-Modul definiert weder `WindowConfig`, `InputConfig` noch
`GraphicsConfig`.

## Dependencies

Die neue Dependency-Richtung ist:

```text
TKingEngine.Modules
  → TKingEngine.API
  → TKingEngine.Composition (Lifecycle-Verträge)
  → bestehende Module-Abhängigkeiten
```

Das neue Configuration-Modul referenziert nicht:

- `Tomlyn`
- `TKE.Infrastructure.Text.Formats.TOML`
- Window-, Input- oder Graphics-Configurationstypen
- `RuntimeSettingsSnapshot`
- `SettingsDiff`
- `SettingsWatcher`
- `SettingsWriter`
- alte Mapper oder Validatoren

Die bestehende `TKE.Composition`-Abhängigkeit auf Infrastructure bleibt im alten
System bestehen und wurde nicht als Teil dieser Phase umgebaut.

## Tests

Die Tests unter `TKingEngine.Test/Modules/Configuration` prüfen:

- typbasierte Registry-Identität
- Registrierung
- doppelte Registrierung
- Retrieval
- Update
- Removal
- fehlende Einträge
- State-Übergänge
- Facade-Zugriff über `IConfig`
- vollständigen ConfigModule-Lifecycle

## Deferred Systems

Nicht Bestandteil dieser Phase:

- Loading
- File Discovery
- TOML-/JSON-/YAML-Auswahl
- Writing
- Persistence
- Runtime Settings
- Reload und Hot Reload
- Mapping
- fachliche Validation
- Apply
- Recreate
- Engine.toml-/Game.toml-Integration
- Migration des bestehenden Root-Configuration-Systems

## Migration Notes

Vorläufige Einordnung:

| Bestehender Bestandteil | Richtung | Begründung |
|---|---|---|
| `ConfigurationSourceRegistry` | MOVE / MERGE | spätere Source-/Configuration-Verwaltung prüfen |
| `ConfigurationLoadResult` | MOVE / REPLACE | aktuelle Load-Pipeline, nicht Teil des neuen Kerns |
| `ConfigurationDataAdapter` | REPLACE | alter Dokument-/Dictionary-Übergang |
| `EngineSettingsMapper` | REPLACE | fachliches Mapping soll später bei Modulen liegen |
| `RuntimeSettingsState` | UNKNOWN | Runtime-Settings nicht Teil des neuen `ConfigState` |
| `RuntimeSettingsSnapshot` | KEEP / MOVE | separat von Configuration-Kern bewerten |
| `SettingsReloadCoordinator` | MOVE / REPLACE | späterer Reload-Lifecycle |
| `ConfigModule` unter `TKE.Root` | REMOVE / MOVE | leerer historischer Stub, nicht aktiviert |

Diese Einordnung verändert in Phase 4 keine bestehenden alten Typen.
