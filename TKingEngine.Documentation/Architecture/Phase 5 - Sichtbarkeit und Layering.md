# Phase 5 Nachtrag - Sichtbarkeit und Layering

Status: Layering-Korrektur abgeschlossen.

## Ownership-Entscheidung

### TKE.Root

Root bleibt der Einstieg und orchestriert den Bootstrap-Aufruf. Die konkreten
Builder bleiben dort:

- `GameCompositionBuilder`
- `GameRuntimeBuilder`

Beide erzeugen beziehungsweise referenzieren konkrete Typen aus
`TKingEngine.Root.Engine.Modules` und `TKingEngine.Core`. Eine Verschiebung in
`TKingEngine.Composition` wuerde eine Composition->Root-Abhaengigkeit oder
einen Zyklus erzwingen. Ihre fachliche Verantwortung ist weiterhin Root-
Orchestrierung, auch wenn sie Composition aufrufen.

### TKE.Composition

Diese Typen wurden aus Root verschoben:

- `GameInstance`
- `GameInstanceRegistry`
- `GameContext`
- `ConfigurationFileRegistration`
- `ConfigurationSourceRegistry`
- `LoadedConfigurationSources`
- `ConfigurationDataAdapter`

Sie beschreiben Game-Runtime-Verwaltung beziehungsweise die Configuration-
Quellen eines konkreten Runtime-Aufbaus. Root verwendet sie, besitzt aber nicht
ihre fachliche Verantwortung.

`ConfigurationSourceRegistry` erzeugt intern den Infrastructure-`ConfigLoader`
und laedt die Quellen. Root startet nur `LoadAvailable()`. Dadurch muss Root
keine Loader- oder Parser-Typen kennen.

### TKE.Internal

`ConfigurationData` ist die gezielte interne Uebergabestruktur zwischen
Composition und Modulen. Sie enthaelt nur rekursive, formatneutrale Daten als
Dictionary/List/Skalar-Werte.

Die Module kennen damit weder `ConfigurationDocument`, `ConfigurationTable`,
`ConfigLoader`, `TomlConfigurationParser` noch `ConfigurationSource`.

`ConfigurationData` ist kein globaler Store und kein Service. Die
InternalsVisibleTo-Beziehung erlaubt den Zugriff nur fuer Composition, Root und
die bereits berechtigten internen Module.

### TKE.Infrastructure.Configuration

Infrastructure besitzt weiterhin ausschliesslich die technische Verarbeitung:

- `ConfigurationSource`
- `ConfigLoader`
- `FileConfigurationSourceReader`
- `IConfigurationParser`
- `TomlConfigurationParser`
- `IConfigurationWriter`
- `TomlConfigurationWriter`
- `ConfigurationDocument` und formatneutrale Parserdaten

Diese Typen werden nicht in TKE.API exportiert und nicht direkt in Modulen
verwendet.

## Datenfluss

```text
TKE.Root
    -> TKE.Composition.ConfigurationSourceRegistry
        -> TKE.Infrastructure.Configuration.ConfigLoader
            -> ConfigurationDocument
        -> ConfigurationDataAdapter
            -> TKE.Internal.Configuration.ConfigurationData
                -> Module.Config()
                    -> Wire()
```

Die Infrastructure-Abhaengigkeit liegt damit an der Composition-Grenze. Die
Module sehen nur die interne Engine-Bruecke.

## Assembly-Aenderungen

`TKingEngine.Composition.csproj` referenziert nun zusaetzlich:

- `TKingEngine.Infrastructure`

und gewaehrt `TKingEngine.Root` gezielten Zugriff auf seine internen
Composition-Typen.

`TKingEngine.Internal.csproj` gewaehrt `TKingEngine.Composition` Zugriff auf
`ConfigurationData`.

Die Root-Assembly bleibt aus praktischen Gruenden weiterhin von mehreren
Schichten abhaengig, weil sie konkrete Module zusammensetzt. Diese Referenzen
werden nicht als allgemeine Erlaubnis fuer Module verstanden.

## Direkte Abhaengigkeiten der Module

Vorher griffen folgende Module direkt auf `TKingEngine.Infrastructure.Configuration`
zu:

- `WindowModule`
- `GraphicsModule`
- `InputModule`
- `CursorModule`

Diese Abhaengigkeiten wurden entfernt. Die Module erhalten jetzt
`TKingEngine.Internal.Configuration.ConfigurationData` und uebernehmen diese
Daten in ihrer jeweiligen `Config()`-Phase.

## API-Grenze

`TKingEngine.API` referenziert weiterhin weder Infrastructure noch Tomlyn.
Game-Code muss keine TOML-Typen verwenden. Die bestehende fachliche
`GameConfig`-Uebergabe bleibt unveraendert.

## Ergebnis der Datei-Pruefung

| Datei | Primaere Verantwortung | Ergebnis |
| --- | --- | --- |
| `GameCompositionBuilder.cs` | konkrete Modul-/Service-Komposition | bleibt Root wegen Root-Modul-Abhaengigkeiten |
| `GameRuntimeBuilder.cs` | Runtime-Aufbau aus konkreten Root-Modulen | bleibt Root wegen Core-/Root-Modul-Abhaengigkeiten |
| `ConfigurationFileRegistration.cs` | Owner/Kind und technische Quelle fuer einen Aufbau | nach Composition verschoben |
| `ConfigurationSourceRegistry.cs` | Quellen eines Aufbaus registrieren und laden | nach Composition verschoben |
| `LoadedConfigurationSources.cs` | geladene Dokumente je Aufbau transportieren | nach Composition verschoben |
| `GameContext.cs` | konkrete GameContext-Komposition | nach Composition verschoben |
| `GameInstance.cs` | Verwaltung eines Game-Runtime-Handles | nach Composition verschoben |
| `GameInstanceRegistry.cs` | Verwaltung mehrerer GameInstances | nach Composition verschoben |

Keine dieser Typen musste nach `TKE.API` verschoben werden. Keine neue
Configuration-Manager- oder Bridge-Hierarchie wurde eingefuehrt.

## Lifecycle

Die Reihenfolge bleibt unveraendert:

```text
Build -> Config -> Register -> Wire -> Validate -> Activate -> Runtime -> Dispose
```

Configuration wird vor `RunBuildPhase()` geladen, interne Daten werden in
`Module.Config()` uebernommen, und die technische Objektverdrahtung bleibt in
`Wire()`. Runtime State bleibt von Configuration getrennt.
