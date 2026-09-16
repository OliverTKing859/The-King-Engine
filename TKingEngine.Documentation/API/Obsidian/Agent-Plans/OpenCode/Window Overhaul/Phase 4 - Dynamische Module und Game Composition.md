# TKingEngine Phase 4 - Dynamische Module und Game Composition

## Abgrenzung

Phase 4 ersetzt die pauschale Modulregistrierung durch eine explizite, deterministische Capability-Composition. Requirements werden nicht über Reflection aus Assemblies gesucht. Die vorhandenen Module bleiben konkrete Implementierungen; die Composition entscheidet, welche davon für eine GameInstance erzeugt werden.

Der vollständige Bootstrapper Overhaul, eine flexible Provider-Auswahl für mehrere Implementierungen, ein vollständig capability-basierter GameContext und ein paralleler Multi-Game-Loop bleiben Folgearbeiten.

## 1. Ausgangszustand

Vor Phase 4 registrierte `EngineBootstrap` immer:

```text
Window, Input, Cursor, Camera, Time, Graphics, Shader,
Assets, Mesh, Texture, Material, Renderer
```

Danach liefen Build, Config, Wire, Validate, Activate und Runtime über die komplette Liste. `ModuleContext.Get<T>` machte implizite Dependencies erst beim Wire sichtbar. Nicht benötigte Module wurden trotzdem erzeugt.

Zusätzliche technische Beobachtungen:

- `GameConfig` war bisher standardmäßig eine Vollausstattung.
- `AssetsModule` und `ShaderModule` hatten eine Wire-Zirkularität: Assets registrierte Shader, Shader benötigte den AssetLoader.
- `GameContext` enthält weiterhin den vollständigen Legacy-Vertrag aller Modulfacades.
- `EngineLoop` benötigt für den vollständigen Window-Runtimepfad weiterhin Time; ein headless Loop kann initialisieren, besitzt aber noch keinen echten externen Tick-Scheduler.

## 2. Requirements und Capabilities

Im öffentlichen Game-Bereich wurden eingeführt:

- `GameCapability`
- `GameRequirements`
- `GameConfig.Requirements`

Capabilities beschreiben, was eine GameInstance benötigt, nicht welche konkrete Modulklasse sie implementiert.

```csharp
new GameConfig
{
    Requirements = new GameRequirements(
        [GameCapability.Time, GameCapability.World])
}
```

Aktuelle Capabilities:

```text
Time, World, Window, Input, Cursor, Camera,
Graphics, Assets, Mesh, Texture, Shader, Material, Renderer
```

`World` ist derzeit eine Composition-Capability ohne Root-Modulimplementierung. Das erlaubt World-/Time-Anforderungen bereits als Graphinput, ohne ein nicht vorhandenes `WorldModule` zu erfinden.

## 3. Dependency Graph

`ModuleCompositionResolver` in `TKingEngine.Composition` enthält die explizite Dependency-Tabelle:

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

Der Resolver:

1. nimmt `GameRequirements` entgegen,
2. ergänzt transitive Dependencies,
3. dedupliziert gemeinsame Capabilities,
4. erzeugt eine deterministische topologische Reihenfolge,
5. erkennt Zyklen und meldet den Dependency-Pfad.

Beispiel:

```text
Renderer
 -> Graphics
 -> Mesh
 -> Shader
 -> Texture
 -> Assets
 -> Window
```

`Graphics` wird trotz mehrerer Consumer nur einmal im Composition-Plan geführt.

Die Assets/Shader-Wire-Kopplung wurde so angepasst, dass Assets den ShaderLoader nur noch verzögert über eine Lambda-Bindung registriert. Damit muss Assets nicht mehr während seines Wire-Schritts auf einen bereits verdrahteten ShaderLoader zugreifen.

## 4. Selektive Composition

`EngineBootstrap` löst vor der Modulregistrierung einen `ModuleCompositionPlan` auf. Es registriert anschließend nur die Capabilities des Plans und verarbeitet sie in topologischer Reihenfolge.

Nicht ausgewählte Module:

- werden nicht konstruiert,
- werden nicht im `ModuleContext` registriert,
- durchlaufen keinen Lifecycle,
- erhalten keine Runtime-Registrierung,
- werden nicht disposed.

Backend-Services werden ebenfalls selektiv registriert:

| Service | Voraussetzung |
| --- | --- |
| Window backend services | `Window` |
| Input backend services | `Input` |
| Cursor backend services | `Cursor` |
| Image backend services | `Texture` |
| Graphics backend services | `Graphics` |

## 5. Scopes

Die Composition wird weiterhin pro `GameInstance` ausgeführt. Jeder Bootstrap-Graph besitzt eigene Modul-, Service- und Runtime-Kontexte.

```text
GameInstance A -> CompositionPlan A -> ModuleGraph A
GameInstance B -> CompositionPlan B -> ModuleGraph B
```

Es gibt keinen globalen `ModuleManager` und keine globale Modul-Singleton-Registry.

Die aktuelle Resolver-Tabelle beschreibt Capability-Dependencies, nicht automatisch Shared-Ressourcen. Ob beispielsweise ein Graphics Device später Shared werden darf, bleibt eine separate Device-/Thread-/Dispose-Entscheidung.

## 6. Lifecycle

Der Lifecycle arbeitet jetzt sinngemäß:

```text
GameConfig.Requirements
    -> ModuleCompositionPlan
    -> selected modules
    -> Build
    -> Config
    -> Service Registration
    -> Wire
    -> Validate
    -> Activate
    -> Runtime
    -> Dispose
```

Die Registration-Reihenfolge entspricht der Resolver-Reihenfolge. Dispose bleibt im `EngineOrchestrator` umgekehrt zur erzeugten Reihenfolge.

## 7. GameContext und optionale Module

Die Runtime-Context-/Config-Trennung bleibt bestehen: `CameraInputConfiguration` ist nicht in `IGameContext`.

Der aktuelle `IGameContext` enthält jedoch noch die historische Vollausstattungsoberfläche mit `Input`, `Window`, `Renderer`, `Material` und weiteren Properties. `GameContext` kann für eine selektive Composition fehlende Module intern als fehlend repräsentieren; die öffentliche API modelliert diese Properties derzeit noch nicht als optionale Capabilities.

Das ist eine bewusste, dokumentierte Folgeaufgabe und keine neue Null-Service-Locator-Struktur. Vor dem finalen Headless-/Optional-Context-Ausbau muss entschieden werden, ob:

- capability-spezifische Teilkontexte eingeführt werden,
- einzelne API-Properties nullable/optional werden,
- oder der Game-Vertrag über explizite Capability-Zugriffe aufgeteilt wird.

Ein Game darf fehlende Services nicht verwenden. Ein Headless Game mit `Time` und `World` kann bereits ohne Window-/Graphics-Module komponiert werden; ein GameContext-Vertrag, der diese Nichtverfügbarkeit typisiert ausdrückt, folgt im späteren API-/Bootstrapper-Schritt.

## 8. Config und Settings

`GameConfig.Requirements` bestimmt die GameInstance-Composition. Die bestehenden technischen `EngineConfig`- und Modul-Settings bleiben vorerst Root-/Backend-Composition-Inputs.

```text
GameConfig.Requirements
    -> Composition Plan
    -> nur benötigte Module
    -> nur benötigte Module Config/Settings
```

Eine Headless-Composition liest keine Window-/Graphics-Module, sobald diese Capabilities nicht angefordert sind. Die konkrete `EngineConfig`-Struktur enthält allerdings weiterhin technische Defaults; ihre vollständige Aufspaltung in EngineConfig/EngineSettings/GameConfig/GameSettings bleibt Teil des späteren Bootstrapper Overhauls.

## 9. Scope- und Ownership-Entscheidungen

| Konzept | Entscheidung |
| --- | --- |
| Capability | öffentliche fachliche Requirement, keine konkrete Implementierung |
| Module | konkrete Lifecycle-/Ressourcenimplementierung |
| Service | registrierte Abhängigkeit innerhalb des gültigen Composition-Scope |
| Facade | öffentliche Runtime-Sicht eines aktiven Moduls |
| Resolver | deterministische Graphauflösung, kein Ressourcenbesitzer |
| Composition Plan | beschreibt ausgewählte Capability-Reihenfolge, besitzt keine Modulinstanzen |
| Engine | besitzt GameInstances und Engine-Infrastruktur |
| GameInstance | besitzt ihren Modul-/Service-/Runtime-Graphen |
| Window | besitzt Window-/native Ressourcen im Window-Scope |
| Shared | nur durch separaten Threading-/Dispose-Vertrag |

## 10. Fehlerdiagnostik

Zyklen werden vom Resolver vor der Modulinstanzierung gemeldet, beispielsweise:

```text
Circular capability dependency detected: A -> B -> A
```

Ein Requirement ohne Provider kann künftig im Resolver als fehlende Capability diagnostiziert werden. In der aktuellen expliziten Tabelle sind alle bekannten Capabilities entweder mit einem Root-Modul oder als `World`-Composition-Capability bekannt.

## 11. Threading

Die Composition führt keine Parallelisierung ein. Build, Wire und Lifecycle bleiben im aktuellen Pfad sequenziell und thread-affin. Der Plan selbst ist immutable nach der Auflösung und enthält keine nativen Ressourcen.

Native Window- und Graphics-Aktivierung bleibt Main-/Render-Thread-affin. Ein späterer Scheduler muss Composition-Erzeugung und Runtime-Aktivierung getrennt planen können.

## 12. Tests und Validierung

Ein separates Testprojekt existiert weiterhin nicht. Verifiziert wurden:

- vollständiger bestehender Root-Build,
- selektive Modulregistrierung kompiliert,
- Resolver nutzt keine Reflection,
- Dependency-Plan dedupliziert gemeinsame Capabilities,
- Zyklenerkennung ist im Resolver implementiert,
- `WindowResizedEvent` und GameInstance-IDs bleiben unverändert getrennte Identitäten,
- `CameraInputConfiguration` bleibt außerhalb von `IGameContext`.

Native Tests für mehrere Fenster und ein echter headless Frame-Scheduler sind noch nicht vorhanden.

## 13. Bewusst offene Punkte

1. `IGameContext` muss für optionale Capabilities noch sauber typisiert werden.
2. `WorldModule` und weitere fachliche Module existieren noch nicht im aktuellen Root-Bestand.
3. Provider-Auswahl bei mehreren Implementierungen ist noch nicht modelliert.
4. Module-Scope-Metadaten und Thread-Affinität sind noch nicht Teil des Descriptor-Vertrags.
5. `EngineConfig` ist weiterhin ein gemischter technischer Composition-Container.
6. Headless `EngineLoop` besitzt noch keinen externen Tick-/Scheduler-Vertrag.
7. Runtime-Close und Module-Dispose müssen im Lifecycle Overhaul weiter entkoppelt werden.
8. Die bestehende `GameContext`-Vollausstattung darf nicht in zukünftigen optionalen API-Verträgen fortgeführt werden.

## 14. Übergabe

Die Engine folgt nun grundsätzlich diesem Modell:

```text
GameConfig.Requirements
    -> Capabilities
    -> Dependency Graph
    -> Composition Plan
    -> benötigte Module
    -> Lifecycle
```

Die statische Vollregistrierung ist nicht mehr die einzige Composition-Route. Der nächste Bootstrapper Overhaul kann den Resolver um echte Module-Descriptoren, Provider, Scopes, optionale Services und capability-spezifische Contexts erweitern, ohne die GameInstance-Ownership neu zu erfinden.
