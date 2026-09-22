# Phase 14 Nachtrag - Composition Scope Correction

## Korrektur

Die übergeordnete Composition-Architektur bleibt erhalten:

```text
TKE.Composition
TKE.Root.Engine.Composition
```

Diese Bereiche sind keine zu entfernenden Legacy-Projekte. Sie enthalten
weiterhin aktive Lifecycle-, Module-, Service-, Game- und Root-Builder-
Verantwortungen.

Die zuvor vorgenommene vollständige Entfernung der Composition-Schicht wurde
deshalb korrigiert.

## Erhalten

`TKE.Composition` enthält weiterhin:

- Module-Lifecycle-Verträge
- Module Context und Registry
- Service Context und Registry
- Runtime Registry
- Module Composition Plan/Resolver
- GameContext
- GameInstance und Registry
- aktive Configuration-Legacy-Typen

`TKE.Root.Engine.Composition` enthält weiterhin:

- `GameCompositionBuilder`
- `GameRuntimeBuilder`
- den aktiven Root-Reload-Consumer

Diese Verantwortungen werden nicht unter neue künstliche Composition-Namespace-
Ersatzstrukturen verschoben.

## Entfernt

Der alte Bereich:

```text
TKE.Root.Engine.Configuration
```

wurde entfernt. Die aktiven Legacy-Configuration-Typen liegen wieder in ihrem
ursprünglichen `TKE.Composition.Configuration`-Bereich, bis ihre Call Sites auf
die neue Configuration-/Module-Options-Architektur migriert sind.

## Aktueller Blocker

`TKE.Composition.Configuration` ist aktuell noch aktiv und wird verwendet von:

- `GameCompositionBuilder`
- `ExternalSettingsReloadPipeline`
- `RuntimeSettingsFacade`
- `SettingsReloadCoordinator`
- `ConfigurationSourceRegistry`
- Root-Startup-Mapping
- Root-Runtime-Persistence

Die Abhängigkeiten umfassen weiterhin:

```text
EngineSettingsMapper
MappedEngineSettings
EngineSettingsValidator
RuntimeSettingsState
RuntimeSettingsSnapshot
RuntimeSettingsDiffCalculator
RuntimeSettingsApplyRouter
SettingsReloadCoordinator
SettingsWriter
RuntimePersistenceState
SettingsWriteOriginTracker
```

Eine Löschung von `TKE.Composition.Configuration` an dieser Stelle würde aktive
Startup-, Reload- und Persistence-Pfade entfernen, ohne dass ihre neuen
modulbesitzenden Ersatzpfade existieren.

## Verifikation

```text
dotnet build The-King-Engine.sln --no-restore
dotnet test The-King-Engine.sln --no-build --no-restore
```

Ergebnis:

- Build erfolgreich
- 0 Warnungen
- 0 Fehler
- 34 Tests erfolgreich

## Abnahme-Status

```text
TKE.Composition erhalten:              PASS
TKE.Root.Engine.Composition erhalten:  PASS
TKE.Root.Engine.Configuration entfernt: PASS
TKE.Composition.Configuration entfernt: FAIL / DEFERRED
```

Die vollständige Entfernung von `TKE.Composition.Configuration` benötigt zuerst
die noch offene Migration der aktiven Mapping-, Runtime-Reload- und Persistence-
Call Sites. Diese Korrektur führt keine neue Composition-Schicht ein und lässt
die bestehende Architektur intakt.
