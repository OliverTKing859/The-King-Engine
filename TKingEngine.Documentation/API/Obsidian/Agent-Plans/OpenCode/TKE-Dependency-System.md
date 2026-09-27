# TKE-Dependency-System (Aktueller Stand)

> Status: **Aktuelle Implementierung nach Phase 8**

## Requirements bis Runtime

```mermaid
flowchart TD
    GAME[GameConfig.Requirements]
    CAP[GameCapability]
    RES[ModuleCompositionResolver]
    PLAN[ModuleCompositionPlan]
    COMP[GameCompositionBuilder]
    LIFE[Module-Lifecycle]
    GAME --> CAP --> RES --> PLAN --> COMP --> LIFE
```

`GameRequirements` ist ein explizites Capability-Set. Die Engine durchsucht keine Assemblies und analysiert Game-Code nicht per Reflection.

## Capabilities

Aktuelle Werte von `GameCapability`:

```text
Time, World, Window, Input, Cursor, Camera,
Graphics, Assets, Mesh, Texture, Shader, Material, Renderer
```

`World` ist derzeit eine Composition-Capability ohne konkrete Root-Modulimplementierung.

## Aktuelle Dependency-Tabelle

```text
Input    -> Window
Cursor   -> Window, Input
Graphics -> Window
Assets   -> Texture
Mesh     -> Graphics
Texture  -> Graphics
Shader   -> Assets
Material -> Shader, Texture
Renderer -> Graphics, Mesh, Shader, Texture
```

Ohne eingetragene Abhängigkeiten sind aktuell:

```text
Time, World, Window, Camera
```

Die Tabelle beschreibt das Resolver-Modell. Sie ist noch keine vollständige deklarative Beschreibung jedes internen `Wire`-Zugriffs.

## Auflösung

`ModuleCompositionResolver.Resolve(GameRequirements)` führt aus:

1. Capability-Eingaben prüfen,
2. transitive Abhängigkeiten traversieren,
3. doppelte Capabilities entfernen,
4. deterministische Reihenfolge erzeugen,
5. Zyklen erkennen,
6. eine `ModuleCompositionPlan`-Ansicht erstellen.

Zyklusfehler enthalten den durchlaufenen Capability-Pfad. Der Resolver erzeugt keine Modulinstanzen und besitzt keine Ressourcen-Lifetime.

## Composition

`GameCompositionBuilder` konsumiert den Plan und stellt die konkreten Root-Modulprovider bereit. Er erzeugt nur ausgewählte Module und Backend-Services und lässt danach `EngineOrchestrator` Build, Config, Wire und Validate ausführen.

```text
Plan
    -> ausgewählte Root-Module
    -> ausgewählte Backend-Services
    -> ModuleContext / ServiceContext
    -> Orchestrator-Lifecycle
```

## Scope

Resolution und Modulinstanzierung erfolgen pro GameInstance. Es gibt keinen globalen Modulgraphen für alle Instances. Shared-Ressourcen werden nicht automatisch angenommen, nur weil zwei Pläne dieselbe Capability enthalten.

## Aktuelle Grenzen

- Provider-Auswahl für mehrere Implementierungen ist nicht implementiert.
- Scope und Thread-Affinität sind noch keine Felder eines Modul-Descriptors.
- Der aktuelle Runtime Builder verlangt Time, weil der bestehende Loop ein Time-Modul benötigt.
- Optionale `IGameContext`-Capabilities sind noch keine capability-spezifischen öffentlichen Verträge.
- Composition-Rollback bei teilweiser Erzeugung ist nicht transaktional.
