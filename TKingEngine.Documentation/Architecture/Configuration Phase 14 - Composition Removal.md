# Phase 14 Nachtrag - TKE.Composition entfernt

## Ergebnis

`TKE.Composition` wurde als Projekt und Namespace-Schicht entfernt.

Ebenfalls entfernt wurde die alte Root-Unterstruktur:

```text
TKE.Root.Engine.Composition
```

## Verschobene Verantwortungen

Die benötigten Verträge und konkreten Verantwortungen wurden nicht in eine neue
Composition-Schicht kopiert, sondern in bestehende Zielbereiche verschoben:

### Lifecycle / Module / Services

Nach:

```text
TKE.Core.Modules
TKE.Core.Services
TKE.Core.Runtime
```

Verschoben wurden insbesondere:

- `IModule`
- Module-Lifecycle-Verträge
- Module Context und Registry
- Service Context und Registry
- Runtime Registry
- Module Composition Plan/Resolver als Core-Module-Auswahl
- `EngineOrchestrator`-Verträge und Abhängigkeiten

### Game Runtime

Nach:

```text
TKE.Root.Engine.Game
```

Verschoben wurden:

- `GameContext`
- `GameInstance`
- `GameInstanceRegistry`

### Root Startup / Runtime / Configuration

Nach:

```text
TKE.Root.Engine.Startup
TKE.Root.Engine.Reload
TKE.Root.Engine.Configuration
```

Verschoben wurden:

- Startup-Builder
- Reload-Consumer
- Legacy-Configuration-Adapter, solange sie noch aktive Call Sites besitzen
- Mapping-/Validation-/Runtime-/Persistence-Typen des noch nicht vollständig
  migrierten Legacy-Pfades

Diese Typen besitzen damit keine `TKE.Composition`-Namespace-Identität mehr.
Ihre verbleibende technische Schuld ist in der Phase-12-/Phase-14-Dokumentation
explizit dokumentiert.

## Projektabhängigkeiten

Entfernt:

- `TKingEngine.Composition`-Projekt aus der Solution
- `ProjectReference` auf `TKingEngine.Composition` aus Core, Modules, Root und Tests
- `InternalsVisibleTo("TKingEngine.Composition")`

Die neue relevante Richtung ist:

```text
TKE.Core
  → API / Internal

TKE.Modules
  → API / Core / Graphics / Internal

TKE.Root
  → API / Core / Modules / Infrastructure / Internal / Graphics

Game
  → API / Root
```

## Namespace-Scan

Im aktiven C#-Code verbleiben keine Referenzen auf:

```text
TKingEngine.Composition
TKingEngine.Root.Engine.Composition
```

Historische Dokumentations- und Changelog-Dateien können weiterhin frühere
Architekturstände erwähnen. Sie sind keine aktiven Assembly-/Code-Abhängigkeiten.

## Verbleibende technische Schuld

Die Entfernung des Composition-Projekts beendet nicht automatisch die gesamte
Legacy-Configuration-Migration. Im Root verbleiben weiterhin aktive Legacy-
Verantwortungen:

- `EngineSettingsMapper`
- `MappedEngineSettings`
- `EngineSettingsValidator`
- `RuntimeSettingsState`
- `RuntimeSettingsSnapshot`
- `RuntimeSettingsDiffCalculator`
- `SettingsReloadCoordinator`
- `ExternalSettingsReloadPipeline`
- `SettingsWriter`
- `RuntimePersistenceState`
- `SettingsWriteOriginTracker`

Diese sind jetzt Root-owned Übergangskomponenten statt Teil einer separaten
Composition-Assembly. Ihre fachliche Migration auf modulbesitzende Options und
Owner-Module bleibt eine gesonderte technische Schuld.

## Verification

```text
dotnet build The-King-Engine.sln --no-restore
dotnet test The-King-Engine.sln --no-build --no-restore
```

Ergebnis:

- Build erfolgreich
- 0 Warnungen
- 0 Fehler
- 34 Tests erfolgreich
- keine aktiven C#-Referenzen auf `TKingEngine.Composition`
- keine aktiven C#-Referenzen auf `TKingEngine.Root.Engine.Composition`
