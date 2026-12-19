---
Datum: 19.12.2026
Aktualisiert: 19.12.2026 – verifiziert gegen Commitstand `f9643cd` (The-King-Engine)
Status: Entwurf – verifiziert; Implementierung bleibt an die Entscheidungsschranke gebunden
Siehe auch:
  - "[[Engine Schichtensystem]]"
  - "[[Engine Keeper]]"
  - "[[Engine Architektur]]"
tags:
  - TKE
  - Architektur
  - Sichtbarkeit
  - API
  - Verträge
---

# 🛡️ Vertragsentwurf: Sichtbarkeit und Assembly-Isolation

## 1. Ziel und verbindliche Leitplanken

Dieser Entwurf beschreibt die Contract-Grenzen, die vor der Entfernung von
`InternalsVisibleTo` implementiert und durch TKE.Keeper abgesichert werden müssen.
Er ändert noch keine Runtime-, Lifecycle-, Composition- oder Modulverantwortung.

Verbindliche Regeln:

1. `TKE.API` ist die einzige Engine-Assembly, die ein Game-Projekt direkt referenzieren
   oder als Engine-Namespace importieren darf.
2. `TKE.Root` bleibt ein interner Start-/Ignition-Einstieg. Es gehört nicht in die
   Game-Projektdatei und wird von einem separaten Launcher/Host verwendet.
3. `TKE.Composition` behält Composition und Lifecycle-Orchestrierung. Es übernimmt
   keine Modul-Domänenlogik und erzeugt keine Graphics- oder Backend-Implementierungen.
4. Jedes Modul bleibt Eigentümer seiner Implementierung, Manager, Ressourcen und
   domänenspezifischen Lifecycle-Aufgaben.
5. `TKE.Modules` ist die vorgesehene Engine-Integrationsschicht zu `TKE.Graphics`.
   `TKE.Composition` und `TKE.Root` dürfen Graphics-Typen weder referenzieren noch
   importieren.
6. `TKE.Internal` enthält ausschließlich bewusst definierte, assemblyübergreifende
   Engine-Verträge und neutrale Übergabedaten. Es wird keine Sammelstelle für
   Implementierungen oder beliebige Hilfstypen.
7. `InternalsVisibleTo` ist kein zulässiger Ersatz für einen Vertrag. Es wird innerhalb
   der TKE-Assemblies vollständig entfernt.

## 2. Vorgesehene Abhängigkeitsrichtung

```text
CyA.Game ─────────────────────────► TKE.API ◄──────────────── TKE.Root
   ▲                                                     ▲       │
   │                                                     │       ▼
Launcher/Host ──────────────────────────────────────────┘  TKE.Composition
                                                               │
                                                               ▼
                                                          TKE.Modules
                                                               │
                                                               ▼
                                                          TKE.Graphics
                                                               │
                                                               ▼
                                                      TKE.Infrastructure
                                                               │
                                                               ▼
                                                     Vulkan / Silk.NET / OS

TKE.Composition ─ ─ ─ TKE.Internal ─ ─ ─ TKE.Modules
```

Die Pfeile bezeichnen die Integrations- bzw. Consumption-Reihenfolge der Schichten
(oberste Verantwortung zuerst), nicht automatisch die Compile-Referenzrichtung jeder
Kante. Für die untere Kette gilt die bestehende, durch Tests und TKE019 bereits
gesicherte Richtung ausdrücklich: `TKE.Infrastructure` referenziert `TKE.Graphics` und
implementiert dessen abstrahierte Verträge; `TKE.Graphics` darf niemals von
`TKE.Infrastructure` abhängig sein (Test
`GraphicsCannotDependOnInfrastructureEvenTransitively`, TKE019,
`BackendIntegrationContractsStayInsideInfrastructure`). Die Linie
`… → TKE.Graphics → TKE.Infrastructure → Vulkan` ist daher als Schichtfolge zu lesen;
die Compile-Abhängigkeit zu Vulkan/Backend bleibt backendseitig in
`TKE.Infrastructure` verankert, wie es die bestehende Architektur vorgibt.

`TKE.Internal` stellt schmale Engine-Verträge für die notwendigen Grenzen bereit.
Eine `ProjectReference` auf `TKE.Internal` ist ausschließlich für Engine-Assemblies
zulässig; sie ist für Games und Launcher/Hosts nicht zulässig.

### Baseline-Abweichungen im bestehenden Projektgraphen

Der Projektgraph ist noch nicht die Ziellinie. Commit `fe06dd3` ("Fixed Dependencys")
hat bereits zwei Kanten entfernt (`Root → Assets` und `Composition → Graphics`). Der
direkte Bestand seit diesem Commit ist:

| Projekt | Direkte TKE-Projektverweise (seit `fe06dd3`) |
|---|---|
| `TKE.Root` | API, Composition, Infrastructure, Internal |
| `TKE.Composition` | API, Core, Infrastructure, Internal, Modules |
| `TKE.Modules` | API, Core, Graphics, Infrastructure, Internal |
| `TKE.Graphics` | Internal, Mathematics |
| `TKE.Infrastructure` | Graphics, Internal |
| `TKE.Core` | API, Internal |
| `TKE.Internal` | API, Mathematics |
| `TKE.API` | Mathematics |
| `TKE.Assets` | keine |

Die beiden entfernten Kanten sind referenzseitig weg, symbolseitig aber noch nicht:
`EngineCompositionBuilder.cs` importiert weiterhin `TKingEngine.Graphics.Primitives`
und verwendet `GraphicsExtent2D`; der Compile-Zugriff läuft transitiv über
`Modules`/`Infrastructure` weiter. Solange TKE019 und der Projektgraphen-Test die
Graphics-Kante von `Composition` nicht sperren, ist die referenzseitige Entfernung
damit nicht wirkungsvoll. Weiter gegen die vorgegebene Linie zu prüfen bleiben:
`Root → Infrastructure/Internal`, `Composition → Core/Infrastructure` und
`Modules → Infrastructure`.
`Core`, `Assets`, `API`, `Mathematics` und `Internal` sind unterstützende Knoten und
brauchen vor Änderungen eine explizite Zuordnung; sie dürfen nicht stillschweigend aus
dem Graphen entfernt werden.

Für die Ziellinie sind `Root → Composition` und `Composition → Module` die oberen
Integrationskanten. Der `Root → API`-Verweis kann für den IGame-Einstieg notwendig sein;
`Root → Infrastructure/Internal` ist dagegen gesondert zu begründen und darf nicht als
Zugriff auf deren Implementierungen dienen. Der konkrete Anlass dafür:
`EngineLoggingFactory` (Root) verwendet
`TKingEngine.Infrastructure.Logger.Console` für das Default-Logging. Die bestehende
`Composition → Core`-Kante ist
ebenfalls offen, solange keine freigegebenen Runtime-Contracts benannt sind.

Die Aussage „API und Internal strikt getrennt“ benötigt ebenfalls eine präzise
Referenzregel: Der Bestand hat `TKE.Internal → TKE.API`. Der Entwurf verlangt mindestens,
dass keine API-Signatur `TKE.Internal` exponiert und keine Internal-Vertragsoberfläche
in Game-Projekten sichtbar wird. Ob auch die bestehende einseitige Projektabhängigkeit
`Internal → API` entfernt werden muss, ist vor der Contract-Migration zu entscheiden
(Signaturen und Empfehlung: 4.3 A8).

Transitive MSBuild-Referenzen sind niemals eine Erlaubnis, fremde Layer-Typen im
Quelltext zu verwenden.

### Aktueller Zustand (verifiziert am 19.12.2026, Commit `f9643cd`)

Die zuvor als uncommittet beschriebenen Projektdateiänderungen sind inzwischen
committet: `fe06dd3` (Entfernen von `Composition → Graphics` und `Root → Assets`; die
geänderte `TKingEngine.Composition.csproj` trägt seither einen UTF-8-BOM am
Dateianfang) und `f9643cd` ("Fixed Dependency VisibleToInternal": Entfernen aller 48
`InternalsVisibleTo`-Items aus den acht TKE-csproj-Dateien).

Folgen für den verifizierten aktuellen Zustand:

- **Die TKE-Solution ist nicht baubar.** `dotnet build The-King-Engine.sln` meldet 260
  Fehler, ausnahmslos `CS0122` ("Zugriff … aufgrund des Schutzgrads nicht möglich"),
  konzentriert auf `TKingEngine.Core` und `TKingEngine.Infrastructure`. 67 verschiedene
  interne Typen aus `TKE.Internal` und `TKE.Graphics` sind nicht mehr zugreifbar (das
  Inventar steht in Abschnitt 4.2.1). `TKingEngine.Graphics` baut clean; `Modules`,
  `Composition`, `Root` und `Test` sind wegen der fehlgeschlagenen Abhängigkeiten
  nicht baubar.
- Ein handgeschriebenes IVT-Attribut überlebt die Item-Entfernung:
  `TKingEngine.Infrastructure/Configuration/InfrastructureConfigurationVisibility.cs`
  deklariert weiterhin `[assembly: InternalsVisibleTo("TKingEngine.Composition")]`.
  Es ist erst mit der Backend-Service-Migration (Abschnitt 4.3, A3) zu entfernen,
  solange `Composition` die Infrastructure-Services noch direkt registriert.
- **CyA (separates Repository, uncommittet):** `CyA.csproj` verliert die direkte
  ProjectReference auf `TKingEngine.Root` sowie das `InternalsVisibleTo`-Item für
  `CyA.Test`. `CyA/Program.cs` verwendet aber weiterhin `using TKingEngine.Root` und
  `EngineIgniter.Ignite(...)`; der Build von `CyA.csproj` scheitert mit genau einem
  Fehler (`CS0234`: Namespace `TKingEngine.Root` fehlt). `CyA.Test` greift zudem auf
  interne CyA-Typen zu (`AtlasPacker`, `ChunkModelMeshBuilder`, `CyAGraphicsSettings`);
  ohne das IVT-Item ist auch `CyA.Test` nicht mehr compilebar. Mathematics bleibt
  direkt referenziert.

Der nicht buildbare Zwischenstand ist bewusst hingenommen und wird durch diesen Entwurf
weder zurückgenommen noch als abgeschlossene Architekturkorrektur behandelt. Er ist kein
Auftrag zum Rollback, sondern der Ausgangspunkt für die Contract-Migration
(Abschnitt 7): Erst die freizugebenden Verträge stellen den Compile-Zustand wieder her.

## 3. Contract-Grenzen nach Verantwortung

### 3.1 Game-Vertrag: `TKE.API`

Enthält ausschließlich absichtlich game-seitige Verträge und Datenmodelle, zum Beispiel:

- `IGame` und Game-Konfiguration;
- Game-seitige Facades/Interfaces für Fenster, Input, Assets, Mesh, Shader, Material,
  Kamera, UI und Rendering;
- stabile Identifiers und Definitionen, die ein Game registrieren oder konsumieren darf.

Nicht in `TKE.API` gehören:

- Engine-Startimplementierung, Root-/Composition-Klassen oder Modul-Lifecycle-Implementierungen;
- Infrastruktur- und Backendverträge, Runtime-Artefakt-IDs oder technische Resolver;
- interne Mutationsmethoden, die Runtime-Zustand einer API-Datenklasse verändern.

**Offener API-Bestand:** `TKE.API` referenziert derzeit `TKE.Mathematics`; CyA importiert
`TKingEngine.Mathematics` direkt und verwendet dessen Vektor-/Matrixtypen. Das ist mit
der strikten API-Exklusivität nicht vereinbar. Vor der Codeumsetzung ist der Game-Vertrag
auf BCL-Typen wie `System.Numerics` oder bewusst API-eigene neutrale Typen umzustellen;
`TKE.Mathematics` darf nicht als stille Game-Ausnahme bestehen bleiben.

Zusätzlich enthalten die API-Shadermodelle `ShaderProgram` und `ShaderProgramVariant`
Runtimezustand, den Modules derzeit über interne Member mutieren. Das ist ein konkreter
Cross-Assembly-Zugriff, nicht bereits ein beschlossener API-Umbau. Vor Änderungen ist zu
entscheiden, ob die öffentlichen Resultate konsequent `IShaderProgram`/
`IShaderProgramVariant` verwenden und die konkreten Runtimeobjekte in Modules liegen.

### 3.2 Engine-Verträge: `TKE.Internal`

Ein Typ gehört nur dann in `TKE.Internal`, wenn alle Kriterien erfüllt sind:

- mindestens zwei TKE-Assemblies müssen ihn tatsächlich verwenden;
- er beschreibt eine Fähigkeit, ein neutrales Übergabemodell oder einen expliziten
  Lebenszyklus-/Runtime-Vertrag;
- er enthält keine konkrete Backend-, Modul-, Composition- oder Infrastrukturimplementierung;
- sein Provider, seine Consumer, Ownership und sein Lifecycle-Zeitpunkt sind dokumentiert;
- seine Verwendung erzeugt keine neue Rückwärtsreferenz im Layergraph.

Vorgesehene Contract-Familien (konkrete Typen erst nach der Call-Site-Prüfung festlegen):

| Familie | Vertrag / Verantwortung | Provider/Owner | mögliche Consumer |
|---|---|---|---|
| Modul-Lifecycle | Registrierung und Lifecycle-Phasen als Verträge, nicht als Orchestrator-Implementierung | Core/Composition | Composition und Module |
| Runtime-Kontext | Threading-, Worker-, Diagnostics- und Loop-Übergaben | Core | Composition, Module, Infrastructure gemäß Policy |
| Plattformübergabe | native Fenster-Handles, neutrale Ereignisse und Plattformdaten | Internal/Infrastructure boundary | Modules, Infrastructure, Core |
| Ressourcenpayload | nur immutable/neutraler Payload, den mehrere Engine-Layer benötigen | jeweiliger Domänenowner | explizit dokumentierte Consumer |
| Provider/Consumer-Metadaten | Deklaration und maschinenprüfbare Policy | Contract-Owner | Keeper und Composition |

**Nicht zulässig:** `EngineOrchestrator`, `EngineLoop`, `WorkerPool`, `ResourceWatcher`,
`GraphicsDevice`, `VulkanBackend`, Modulklassen oder Composition-Builder als öffentliche
`TKE.Internal`-Typen. Dafür sind owner-seitige Implementierungen und kleine Verträge zu
trennen.

### 3.3 Modul-Integrationsverträge: `TKE.Modules`

`TKE.Modules` darf seine erforderlichen Graphics- und Infrastrukturbeziehungen intern
zusammenführen. Seine Composition-seitige Oberfläche darf nur Module-Integration
ausdrücken, zum Beispiel:

- module-owned Registrierung/Beiträge für den Orchestrator;
- provider-owned Verträge für Runtime-Bindings, Plattformereignisse und Modul-Facades;
- eine neutrale Resize-/Presentation-Übergabe ohne `GraphicsExtent2D` oder sonstige
  `TKE.Graphics`-Typen in Composition;
- modulbezogene Hook-Verträge wie „Plattformkommando verarbeiten“ oder
  „Game-Thread-Ereignis anwenden“.

Diese Oberfläche darf nicht zu einem zentralen Module-Host werden. Ein Modul bleibt
verantwortlich für seine eigenen Konstruktoren, Manager, Services, Ressourcen und
Lifecycle-Operationen. Ein Adapter darf nur die tatsächlich benötigte Composition-
Integration bündeln; er darf nicht die Module gegeneinander implementieren.

`TKE.Composition` darf weder einzelne Modulimplementierungen noch deren Manager oder
`TKE.Graphics`-Typen importieren. Der konkrete Bestand zeigt derzeit Composition-Call-Sites
für Module, Runtime-Komponenten und Graphics-Resize. Diese müssen einzeln den jeweiligen
Owner-Verträgen zugeordnet werden, statt nur die `using`-Direktive zu entfernen.

### 3.4 Graphics-/Backend-Grenze

- `TKE.Graphics` definiert die abstrahierte GPU-/Command-/Presentation-Oberfläche, die
  `TKE.Infrastructure` implementiert.
- Plattform- und Vulkanimplementierungen, darunter konkrete Win32-Präsentationsziele,
  bleiben in `TKE.Infrastructure`.
- `TKE.Modules` darf die abstrahierten Graphics-Verträge verwenden und an die
  Modul-Facades/Renderer anbinden.
- `TKE.Composition` und `TKE.Root` dürfen keine `TKE.Graphics`-Typen referenzieren.
- Kein konkreter Infrastructure-Backendtyp wird zu einem öffentlichen Graphics- oder
  Internal-Vertrag erhoben.

## 4. Auditergebnis und zu behandelnde Zugriffspunkte

### 4.1 `InternalsVisibleTo`

**Stand nach `f9643cd`:** Alle im Originalentwurf inventarisierten
`InternalsVisibleTo`-Items sind aus den acht TKE-csproj-Dateien entfernt. Die ehemalige
Freigabeliste (Baseline für die Migrationsprüfung) lautete:

| Assembly | Ehemals freigegebene Assemblies |
|---|---|
| `TKingEngine.API` | Modules, Root, Test |
| `TKingEngine.Core` | Modules, Composition, Test |
| `TKingEngine.Graphics` | Modules, Composition, Infrastructure, Root, Test |
| `TKingEngine.Infrastructure` | Root, Modules, Test; zusätzlich Assemblyattribut für Composition |
| `TKingEngine.Internal` | Graphics, Infrastructure, Core, Composition, Modules, Root, Test |
| `TKingEngine.Modules` | Composition, Root, Test |
| `TKingEngine.Composition` | Root, Test |
| `TKingEngine.Root` | Test |

Davon überlebt nur das handgeschriebene Assembly-Attribut in
`InfrastructureConfigurationVisibility.cs` (→ Composition); es ist bewusst erst mit der
Backend-Service-Migration (4.3 A3) zu entfernen.

`CyA.csproj` deklarierte zusätzlich `InternalsVisibleTo` für `CyA.Test`; das Item ist
in der uncommitteten Arbeitskopie von `CreateYourAdventure` bereits entfernt. Die
dahinterliegenden Friend-Zugriffe sind inventarisiert (4.3 A10): `CyA.Test` verwendet
die internen CyA-Typen `AtlasPacker`, `ChunkModelMeshBuilder` und `CyAGraphicsSettings`.

`KeeperArchitectureTests.InternalsVisibleToEntriesMatchTheReviewedAssemblyAllowlist`
prüft derzeit noch eine nichtleere Allowlist. Diese Regel muss auf „keine Einträge"
umgestellt werden; der Test ist erst wieder ausführbar, wenn die Solution kompiliert.
Testzugriffe, die aktuell auf Friend-Sichtbarkeit beruhen (insbesondere `TKingEngine.Test`
verwendet interne Typen aller Assemblies, u. a. `typeof(ConfigModule)`), werden einzeln
inventarisiert und auf öffentlich beobachtbare Verträge/Verhalten umgestellt.

### 4.2 Cross-Assembly-Nutzung

Ein erster versuchsweiser vollständiger Entzug der Freigaben zeigte mehrere hundert
Compilerdiagnosen. Die wichtigsten Cluster sind:

- Core-Runtime-Implementierungen, die Composition direkt erzeugt und steuert;
- konkrete Modultypen und modulinterne Runtime-Hooks, die Composition direkt nutzt;
- Infrastructure-Service-Implementierungen, die Composition derzeit direkt registriert;
- Module, die Core-, Internal-, Infrastructure- oder API-Details per Friend-Zugriff
  konsumieren;
- API-Shaderobjekte, deren interne Runtime-Mutation aus Modules erfolgt.

Diese Zugriffe werden in einer Zuordnungstabelle (Quelle → Zieltyp/Member → Zweck →
Owner → Ersatzvertrag) einzeln behandelt. Eine pauschale Umstellung auf `public` ist
ausgeschlossen. Die Shader-Runtime-Daten sind insbesondere von den game-seitigen
Shader-Interfaces zu trennen.

Konkrete Composition-Call-Sites im Bestand:

| Call-Site | Zugriff heute | Contract-Frage |
|---|---|---|
| `EngineCompositionBuilder.Build` | erstellt `EngineThreadingContext`, `WorkerPool`, `EngineDiagnosticsSink`, `EngineGameThreadServices`, `EngineOrchestrator`, `EngineLoopWindowAdapter` und `EngineLoop` direkt | Welche Runtime-Erzeugungs-/Kontrollverträge dürfen Composition sehen, ohne Core-Implementierungen zu exponieren? Lifecycle-Orchestrierung bleibt bei Composition. |
| `ModuleRegistration.Register` | instanziiert konkrete Klassen aller Module | Wie liefert jedes Modul seinen eigenen Composition-Beitrag, ohne dass Modules zu einem zentralen Host werden? |
| `ServiceRegistration.Register` | erstellt konkrete Infrastructure-Service-Implementierungen für Window, Input, Cursor, Image, Graphics, ImGui und ShaderCompiler | Wie registriert jeder jeweilige Owner seine Services über eine modul-/provider-owned Registrierung, ohne Composition → Infrastructure? |
| Render-Resize-Bindung | Composition konstruiert `GraphicsExtent2D` und ruft `modules.Graphics.Resize(...)` | Welche neutrale Resize-/Window-Übergabe wird von `TKE.Modules` angeboten, ohne Graphics-Typen in Composition? |
| Runtime-Shutdown-Bindung | Composition hält Core-Implementierungen und greift auf `modules.Window` zu | Welche Lifecycle- und Window-Control-Verträge bilden die Grenze, ohne Core-/Modulklassen direkt zu kennen? |

### 4.2.1 Verifiziertes Fehlerinventar nach `f9643cd` (19.12.2026)

Der vollständige IVT-Entzug (`f9643cd`) erzeugt 260 `CS0122`-Fehler, ausnahmslos
"Zugriff … aufgrund des Schutzgrads nicht möglich". Verteilung: `TKingEngine.Core`
(Runtime-/Loop-/Threading-Dateien) und `TKingEngine.Infrastructure` (Backend-,
Window-, Input-, Image-, Overlay-, ShaderCompiler-Dateien). `TKingEngine.Graphics`
kompiliert clean (verwendet ausschließlich public Internal-Typen); `Modules`,
`Composition`, `Root` und `Test` sind wegen der Abhängigkeitssperre nicht baubar.

Die 67 nicht mehr zugreifbaren Typen gruppieren sich nach Owner:

| Owner (Assembly) | nicht mehr zugreifbare Typen (Auswahl/Vollzählung) | Consuming-Konsumenten |
|---|---|---|
| `TKE.Internal` | `IEngineThreadingContext`, `IEngineWorkerPool`, `IEngineWorkerJob`, `IEngineWorkerResult`, `IEngineGameThreadServices`, `ThreadRole`, `ThreadingLifecycleState`, `PlatformInputEvent`, `IWindowDevice`, `IWindowContext`, `IWindowResource`, `IWindowPlatform`, `IWindowInputContext`, `INativeWindowHandle`, `WindowCreationData`, `WindowBackendSettings`, `WindowBounds`, `CursorSettings`, `ICursorConfinementCapability`, `InputConfig`, `InputSettings`, `IInputDeviceCycle`, `IInputSink`, `IMouseDeltaReset`, `IImageService`, `DecodedImage`, `IOverlayBackend`, `IOverlayBackendFactory`, `IShaderCompiler`, `IShaderReflector`, `FrameContextSnapshot`, `ModuleContractPolicyAttribute` | Core, Infrastructure, Modules, Composition |
| `TKE.Graphics` | `GraphicsDevice`, `GraphicsExtent2D`, `GraphicsBuffer`, `GraphicsBufferDescriptor`, `GraphicsBufferUsage`, `GraphicsImage`, `GraphicsImageDescriptor`, `GraphicsImageFormat`, `GraphicsImageView`, `GraphicsImageViewDescriptor`, `GraphicsSampler`, `GraphicsSamplerDescriptor`, `GraphicsCommandEncoder`, `GraphicsPipelineDescription`, `GraphicsPipelineContractDescription`, `ComputePipelineDescription`, `PipelineLayoutDescription`, `GraphicsShaderModuleDescription`, `GraphicsPresenter`, `GraphicsSurface`, `GraphicsSubmission`, `GraphicsTransferBatch`, `GraphicsTransferFence`, `GraphicsVertexLayout`, `GraphicsResourceSet`, `GraphicsAdapter`, `GraphicsCapabilities`, `GraphicsDeviceLimits`, `GraphicsFeatureSupport`, `GraphicsConfig`, `GraphicsSettings`, `PresentationDescription`, `INativePresentationTarget`, `Win32PresentationTarget`, `OverlayOptions` | Infrastructure (direkt), Modules/Composition/Root (transitiv) |

Zusätzlich benannte, im Originalentwurf noch nicht erfasste Cluster:

- **Contract-Metadaten:** `ModuleContractPolicyAttribute` (und
  `EngineOwnedResourceAttribute`) sind `internal` in `TKE.Internal`, werden aber von
  Core, Infrastructure und Modules angewendet sowie von TKE007 und
  `KeeperArchitectureTests` reflexiv ausgewertet → ohne IVT für alle Consumer
  unsichtbar (siehe 4.3 A1).
- **HotReload:** `TKingEngine.Core.HotReload` (`ResourceWatcher`,
  `ResourceChangeStabilizer`, `ResourceChange`, `ResourceChangeType`,
  `StableResourceChange` — alle `internal`) wird von
  `Modules.Shader.HotReload.ShaderHotReloadCoordinator` und
  `Modules.Configuration.ConfigurationService` direkt instanziiert
  (ehemaliges IVT Core→Modules) → siehe 4.3 A9.
- **Implementierung in `TKE.Internal`:** `EngineDiagnosticsSink` (und der zugehörige
  `EngineDiagnosticsStore`) sind konkrete Klassen in `TKE.Internal` und verletzen das
  Internal-Kriterium aus 3.2 ("keine Implementierungen"); ihr Owner ist festzulegen
  (siehe 4.3 A5).

## 4.3 Contract- und Factory-Signaturen (Vorschläge zur Abstimmung)

Die folgenden Signaturen beantworten die offenen Contract-Fragen aus Abschnitt 8 als
konkrete Entwurfsvorschläge. Sie sind nicht bindend und starten keine Implementierung;
jede Signatur tritt erst in Kraft, wenn die zugehörige Entscheidung bestätigt wurde
(Entscheidungsschranke am Ende). Alle Vorschläge erfüllen die Keeper-Kriterien aus
Abschnitt 3.2: dokumentierter Owner, keine Implementierungen, keine Rückwärtsreferenz
im Layergraphen, keine redundanten Vertragsdefinitionen.

### A1 — Contract-Metadaten nach `TKE.Internal` öffnen

`ModuleContractPolicyAttribute` und `EngineOwnedResourceAttribute` sind aktuell
`internal`. Vorschlag: beide auf `public` in `TKE.Internal` heben. Sie sind reine
Contract-Metadaten ohne Verhalten und damit genau jene Typen, für die `TKE.Internal`
als Vertragsbrücke existiert. Provider/Consumer bleiben wie heute in den
Attribut-Daten dokumentiert. Keine Factory nötig; TKE007 und die Policy-Tests bleiben
unverändert gültig.

### A2 — Modul-Beiträge für Composition (ersetzt `ModuleRegistration`)

Ist-Zustand: `ModuleRegistration.Register` instanziiert 14 konkrete Modulklassen
(`internal` in Modules) und meldet sie als `IModule` (public in Core) an; die
`EngineModules`-Record hält konkrete Typen für die späteren Runtime-Bindings.

Zielbild: Modulklassen bleiben `internal`; Composition sieht ausschließlich Verträge.
Vorschlag — ein provider-owned Creation-Entry pro Modul:

```csharp
// TKE.Modules.Graphics (public; neben Contracts/Facades einzige weitere Surface des Moduls)
namespace TKingEngine.Modules.Graphics;

public static class GraphicsModuleEntry
{
    public static IModule Create(ILogger logger, GraphicsModuleOptions options);
}
```

- `IModule` (public in Core) bleibt die Lifecycle-Identität für `IModuleRegistry`.
- Domänenspezifische Zugriffe (heute `modules.Time.EngineTime`, `modules.Window.Device`,
  `modules.Graphics.Resize(...)`, `modules.Input.PollPlatformDevices` …) laufen über
  die öffentlichen Modul-Verträge des jeweiligen Moduls (A3/A4) statt über konkrete
  Klassen; die `EngineModules`-Record wird durch eine vertragstypisierte
  Zugriffsansicht ersetzt.
- Factory-Prüfung (Auftrag Abschnitt 5): Der Entry ermöglicht genau eine
  architekturkonforme Instanziierung des eigenverantwortlichen Moduls; er instantiiert
  keine fremden Module, übernimmt keine Composition-Entscheidung und wird nicht von
  Modules zentral verwaltet.
- Verworfen: Modulklassen `public` machen (unbegründete Sichtbarkeitserweiterung) oder
  eine zentrale `EngineModuleFactory` in `TKE.Modules` (verbotener zentraler
  Modul-Host).

### A3 — Backend-Services owner-seitig registrieren (ersetzt `ServiceRegistration`)

Ist-Zustand: Composition instanziiert `new WindowBackendServices()` und die fünf
weiteren Backend-Service-Implementierungen (alle `internal` in Infrastructure) und
registriert die `internal` Vertragstypen (`IWindowBackendServices` etc.) in den
`IServiceRegistry`; Module konsumieren sie in `Wire` über `IServiceContext`.

Zielbild: kein Composition-Zugriff auf Infrastructure-Implementierungen; jedes Modul
verantwortet seine eigenen Backend-Services. Vorschlag — Owner-Registrierungsvertrag
mit Aufruf in der bestehenden Phase "Service Registration" (vor `RunBuildPhase`; die
Lifecycle-Reihenfolge bleibt unverändert):

```csharp
// TKE.Core (public; Core ist der Lifecycle-Contract-Owner)
public interface IBackendServiceRegistrar
{
    void RegisterBackendServices(IServiceRegistry services);
}
```

- Jedes Modul, das Backend-Services benötigt, implementiert diesen Vertrag modulowner-
  seitig; z. B. erzeugt `WindowModule.RegisterBackendServices` seine eigenen
  `IWindowBackendServices`-Implementierung und registriert sie.
- Composition ruft ausschließlich `if (module is IBackendServiceRegistrar registrar)
  registrar.RegisterBackendServices(services);` auf — Interface-Polymorphie, keine
  konkrete Modulklasse, keine Infrastructure-Referenz in Composition.
- Reihenfolgebedingung (verifiziert): Modul-Konsum findet in `Wire` statt
  (`WindowModule.Wire` → `services.Get<IWindowBackendServices>()`); die Registrierung
  muss daher vor der Wire-Phase bleiben — deshalb Aufruf in der bestehenden
  Service-Registrationsphase und nicht in einem späteren Modul-Hook.
- Die `I*BackendServices`-Verträge werden in Infrastructure `public` gehoben; der
  Verbleib im Namespace `TKingEngine.Infrastructure.*` ist Pflicht (Test
  `BackendIntegrationContractsStayInsideInfrastructure`, TKE015). Ihre Signaturen
  müssen vertragsfähig werden: `IWindowBackendResolver` (derzeit `internal` in
  Infrastructure) und Daten wie `WindowCreationData` sind im Einzelfall zu prüfen —
  entweder public im Owner oder Ersatz durch neutralen Payload.

### A4 — Neutrale Resize-/Plattform-Übergabe (Composition ↔ Graphics-/Window-Modul)

Ist-Zustand: `EngineCompositionBuilder` konstruiert `GraphicsExtent2D`
(`TKingEngine.Graphics.Primitives`) und ruft `modules.Graphics.Resize(...)` auf.

Vorschlag — provider-owned Vertrag des Graphics-Moduls, `public` in Modules:

```csharp
// TKE.Modules.Graphics.Contracts (public)
[ModuleContractPolicy("Graphics", "Composition")]
public interface IGraphicsPlatformContract
{
    IGraphics Graphics { get; }
    void Resize(uint width, uint height);   // neutrale Primitives statt GraphicsExtent2D
}
```

- `GraphicsExtent2D` bleibt in Modules/Graphics; die Übersetzung erfolgt modulintern.
- Variante mit neutralem Internal-Payload (`readonly record struct EngineExtent(uint
  Width, uint Height)` in `TKE.Internal`) nur, wenn mehrere Assemblies den Extent-Typ
  tatsächlich benötigen. Derzeit tut das nur Composition → das Keeper-Kriterium
  "mindestens zwei Consumer" spricht gegen die Internal-Variante (keine unnötige
  Abstraktion).
- Analog ist für die Window-Plattformbindung (`EngineLoopWindowAdapter`-Bindings:
  `Loaded`, Command-Pump, Close-Request, Platform-Input-Poller) ein öffentlicher
  Window-Modul-Vertrag für Composition vorzusehen, statt `IWindowDevice` und
  Core-Adaptertypen in Composition zu halten.

### A5 — Runtime-Erzeugung für Composition (Core über `TKE.Internal`)

Ist-Zustand: Composition erzeugt `EngineThreadingContext`, `WorkerPool`,
`EngineGameThreadServices`, `EngineOrchestrator.Create(...)`, `EngineLoop`,
`EngineLoopWindowAdapter`, `EngineContext`, `GameLifecycleAdapter`, `EventBus` und
`EngineLoopRegistry` direkt (alle `internal` in Core bzw. Internal).

Vorschlag — Factory-Contract in `TKE.Internal`, Provider Core; die Factory-Selbst-
instanziierung erfolgt über einen einzigen public static Entry in Core:

```csharp
// TKE.Internal (public contracts; Provider: Core)
public interface IEngineRuntimeFactory
{
    IEngineThreadingContext CreateThreadingContext();
    IEngineWorkerPool CreateWorkerPool(IEngineThreadingContext threading, ILogger logger, int workerCount);
    IEngineDiagnosticsSink CreateDiagnosticsSink();
    IEngineGameThreadServices CreateGameThreadServices();
    IEngineOrchestratorContract CreateOrchestrator(ILogger logger);
    IEngineLoopContract CreateLoop(EngineLoopCreationData data);
}

public interface IEngineOrchestratorContract
{
    IModuleRegistry ModuleRegistry { get; }
    IServiceRegistry ServiceRegistry { get; }
    void RunBuildPhase();
    void RunConfigurePhase();
    void RunWirePhase();
    void RunValidatePhase();
    void RunActivatePhase();
    void RunRuntimePhase(IRuntimeRegistry registry);
    void RunShutdownPhase();
    void RunDisposedPhase();
    void RunRenderDisposedPhase();
    void RollbackComposition();
    void AcknowledgeRuntimeShutdownComplete();
}

public interface IEngineLoopContract
{
    Action Run { get; }
    IEngineLoopLifecycleContract Lifecycle { get; }   // RegisterUpdate / RegisterFixedUpdate
    void ConfigureGameThread(/* Game-Thread-Bindungen */);
    void ConfigureRenderThread(/* Render-Thread-Bindungen */);
    void ConfigureRenderRate(int renderRateHz);
    void BindRuntimeShutdown(Action closeRuntime);
    void BindRuntimeCompletion(Action completeShutdown);
    void BindRuntimeDisposal(Action dispose);
    void StartWorkerPool();
    void StartRenderThread();
    void StartGameThread();
    void StopGameThread();
    void StopRenderThread();
    void StopWorkerPool();
    void DisposeLifecycleSystems();
    // + die von Composition gebundenen Post-/Wake-Mitglieder
}

// TKE.Core (public static Entry; Implementierungen bleiben internal)
public static class EngineRuntimeFactory
{
    public static IEngineRuntimeFactory Instance { get; }
}
```

- Die bereits in `TKE.Internal` existierenden Verträge (`IEngineThreadingContext`,
  `IEngineWorkerPool`, `IEngineWorkerJob`, `IEngineWorkerResult`,
  `IEngineGameThreadServices`, `IEngineLoopRegistry`, `ThreadRole`,
  `ThreadingLifecycleState`, `PlatformInputEvent`) werden auf `public` gehoben, sofern
  sie die Kriterien aus 3.2 erfüllen — sie sind bereits Verträge/Übergabedaten, keine
  Implementierungen.
- `EngineLoopCreationData` ist ein neutraler Internal-Payload (WindowId, Threading,
  WorkerPool, Logger, Diagnostics, TimeUpdater, Window-Surface) statt der konkreten
  Core-Konstruktorsignatur.
- Factory-Prüfung (Auftrag Abschnitt 5): Die Factory instantiiert ausschließlich eigene
  Core-Runtime-Objekte, erzeugt keine verbotene Assembly-Abhängigkeit (Core→Internal
  existiert bereits) und trifft keine Composition-Entscheidung.
- Offene Teilfrage (Owner-Klärung, keine Verantwortungsverschiebung):
  `EngineDiagnosticsSink`/`EngineDiagnosticsStore` sind konkrete Klassen in
  `TKE.Internal`. Ihr Owner ist festzulegen (Vorschlag: Core; der Vertrag
  `IEngineDiagnosticsSink` bleibt in Internal). Bis zur Entscheidung bleibt der
  Status quo unverändert.

### A6 — Shader-API: Runtime-Mutation aus Modules entfernen

Ist-Zustand: API-`ShaderProgram`/`ShaderProgramVariant` (public) haben internalen
Konstruktor, internal Setter und `UpdateRuntime(...)`; `IShaderProgramQuery.TryGetProgram`
liefert den konkreten Typ `ShaderProgram`; `Modules.Shader.Facade.ShaderFacade` mutiert
über das ehemalige IVT API→Modules.

Vorschlag — die Shader-API bleibt interfacebasiert (verbindliche Vorgabe):

```csharp
// TKE.API (public) — nur noch Result-Views:
public interface IShaderProgramQuery
{
    bool TryGetProgram(ShaderProgramId id, out IShaderProgram program);
}
// Analog: IShaderProgramRegistration / IShaderVariantQuery-Rückgaben auf
// IShaderProgram / IShaderProgramVariant umstellen.

// TKE.Modules.Shader (internal) — mutable Runtime-Objekt:
internal sealed class ShaderProgramRuntime : IShaderProgram
{
    // UpdateRuntime(...), Status-/Diagnostics-/Fingerprint-Mutationen bleiben hier.
}
```

- Die API-Klassen `ShaderProgram`/`ShaderProgramVariant` werden entfernt oder zu
  immutablen Snapshots, die ausschließlich die Modul-Facade aus dem Modul-Inneren
  erzeugt (Teilentscheidung, Abschnitt 8).
- Für Game-Code ist die Umstellung sourcekompatibel: Games können die konkreten
  API-Shaderklassen derzeit nicht konstruieren (Konstruktoren sind internal) und
  konsumieren Registrierungs-/Query-Verträge.

### A7 — Mathematics (API-Signaturen und Game-Referenz)

Ist-Zustand (verifiziert): öffentliche API-Signaturen exponieren
`TKE.Mathematics`-Typen — `ICamera` (`Vec3F<float>`, `Quat<float>`, `Mat4x4<float>`),
`IWindow` (Vector2-Typen), `IRenderer` (Albredo), `IInputMouseState`/`IInputScrollState`
(`Vec2F<double>`). CyA verwendet `Vec3F<float>`, `Vec2F<float>` und `Mat4x4<float>`
direkt. TKE006 erlaubt Mathematics derzeit in API-Signaturen
(`IsAllowedPublicApiType`, Whitelist `TKingEngine.Mathematics`); TKE014 erlaubt die
Game-Referenz auf Mathematics und `Root.EngineIgniter`.

Optionen:

- **M1 — BCL-Typen:** API-Signaturen auf `System.Numerics` umstellen. Deckt
  `Vec3F<float>`→`Vector3`, `Quat<float>`→`Quaternion`, `Mat4x4<float>`→`Matrix4x4` ab.
  Lücke: `Vec2F<double>` (Mouse-Position/-Delta) hat kein `System.Numerics`-Pendant →
  Teilentscheidung nötig (float-Vektor oder ein einziger API-eigener double-Vektor).
- **M2 — API-eigene neutrale Typen:** nur die tatsächlich in öffentlichen Game-
  Signaturen benötigten Typen nach `TKE.API` ziehen (Maßgabe Abschnitt 6: keine
  pauschale Verschiebung). Volle Kontrolle über Generik (`Vec2F<T>`), kostet ein
  paralleles Typensystem mit Mapping in den Modulen.
- **M3 — Mathematics als Game-Ausnahme bestehen lassen:** unzulässig, solange die
  API-Exklusivität verbindlich bleibt; nur durch ausdrückliche Entscheidung wieder
  öffnbar.

Empfehlung zur Abstimmung: M1 für die float-basierten Typen; für `Vec2F<double>`
entweder float-Umstellung oder ein einziger API-eigener double-Vektor. Mindestens eine
Entscheidung ist vor der Camera-/Input-Migration fällig, da TKE006 und TKE014 erst
danach umgestellt werden können.

### A8 — `TKE.Internal → TKE.API` (Richtungsentscheidung)

Ist-Zustand (verifiziert): `TKE.Internal` verwendet API-Typen in Vertragssignaturen —
`IWindowContext`/`WindowConfig`/`WindowChangedEvent` → `API.Module.Window`,
`PlatformInputEvent` und die Input-Sinks → API-Input-Mapping, `MeshVertexLayout` →
API-Mesh-Elemente, `Texture`/`TextureRenderData` → API-Texture, `ConfigurationData`/
`EngineRuntimeContracts` → `API.Core.Game`. Die umgekehrte Richtung ist per TKE019
bereits verboten (API verbietet Internal) und für Signaturen per TKE006 abgesichert.

Optionen:

- **I1 — einseitige Kante behalten:** "strikt getrennt" bedeutet dann: keine
  API-Signatur exponiert Internal-Typen (TKE006), keine Internal-Typen erreichen die
  Game-Compile-Fläche (TKE014 + Game-Boundary-Tests). `Internal → API` bleibt als
  kontrollierte Einweg-Abhängigkeit stehen, weil Internal-Verträge sich auf die
  game-seitigen Neutraldaten der API stützen.
- **I2 — Kante entfernen:** erforderte neutrale Duplikate der API-Typen in Internal →
  redundante Vertragsdefinitionen (nach 3.2 ausgeschlossen) und doppelte Typensysteme
  für dieselben Konzepte.

Empfehlung zur Abstimmung: I1, abgesichert durch TKE006/TKE014 plus eine explizite
Keeper-Zeile "Internal→API einseitig zulässig; keine API-Signatur referenziert
Internal" (die zweite Hälfte deckt TKE006 bereits ab).

### A9 — HotReload-Cluster (neu inventarisiert)

Ist-Zustand: `TKingEngine.Core.HotReload` (`ResourceWatcher`,
`ResourceChangeStabilizer`, `ResourceChange`, `ResourceChangeType`,
`StableResourceChange` — alle `internal`) wird von `ShaderHotReloadCoordinator`
(Shader-Modul) und `ConfigurationService` (Configuration-Modul) direkt instanziiert.

Vorschlag: Core bleibt Owner der HotReload-Verantwortung (keine Verschiebung). Core
stellt einen public Contract bereit (z. B. `IResourceWatcherFactory`/
`IResourceObservationContract` in `TKingEngine.Core.HotReload`, Provider "Engine",
Consumer "Shader" und "Configuration" via `ModuleContractPolicy`); die Module
konsumieren ihn über `IServiceContext`. Composition bleibt außerhalb des Clusters. Die
konkrete Signatur folgt der Call-Site-Inventarisierung in der Migration.

### A10 — CyA.Test und interne Game-Typen

Ist-Zustand (verifiziert): `CyA.Test` verwendet `AtlasPacker`,
`ChunkModelMeshBuilder` und `CyAGraphicsSettings` — alle `internal` in CyA. Das
IVT-Item für `CyA.Test` ist in der uncommitteten Arbeitskopie entfernt; `CyA.Test` ist
damit nicht mehr compilebar.

Optionen (Game-seitige Entscheidung, Abschnitt 5):

- Testbare Einheiten über einen öffentlichen Seam stellen (public Entry-Points in CyA,
  die ausschließlich Test/Host nutzen), oder
- Tests auf öffentlich beobachtbares Verhalten (API-Verträge) umstellen und interne
  Typprüfungen entfernen.

Keine der Optionen darf über ein neues `InternalsVisibleTo` umgesetzt werden.

## 5. CyA und Startintegration

`CyA.csproj` darf als Game-Projekt ausschließlich `TKingEngine.API` direkt referenzieren.
`using TKingEngine.Root`, `using TKingEngine.Mathematics` und alle weiteren
TKE-Namespaces außerhalb von `TKingEngine.API` sind dort unzulässig.

Ist-Zustand (verifiziert): Die uncommittete Änderung an `CyA.csproj` hat die direkte
Root-ProjectReference und das IVT-Item für `CyA.Test` entfernt; `Program.cs` importiert
aber weiterhin `TKingEngine.Root` und ruft `EngineIgniter.Ignite` auf — `CyA.csproj`
scheitert mit genau einem `CS0234`-Fehler (Namespace `TKingEngine.Root` fehlt). Das
Game-Projekt ist damit noch nicht über einen Host integriert. `TKE.Mathematics` bleibt
als direkte Referenz bestehen, und `CyAGame.cs` importiert weiterhin die
Mathematik-Namespaces (`Vec3F<float>`, `Vec2F<float>`, `Mat4x4<float>` über `ICamera`,
`IInput` und Renderer-Pfade). CyA.Test verwendet interne CyA-Typen (`AtlasPacker`,
`ChunkModelMeshBuilder`, `CyAGraphicsSettings`) — siehe 4.3 A10.

Der Start erfolgt über einen separaten Launcher/Host:

```text
CyA.Game ──► TKE.API
CyA.Launcher/Host ──► TKE.Root + CyA.Game
```

Der Launcher ist eine Startintegration, kein Spielprojekt. Er darf keine internen Typen
in die Compile-Fläche des Game-Projekts durch transitive Referenzen durchreichen. Der
Game-Typ implementiert nur den vorhandenen API-Gamevertrag; Root/Ignition bleibt im Host.

CyA.Test ist separat zu prüfen (verifiziert, 4.3 A10): Tests auf interne
Game-Implementierungen dürfen nicht durch `InternalsVisibleTo` legitimiert werden. Sie
sind auf öffentlich beobachtbares Verhalten/API-Verträge umzustellen.

## 6. Keeper-Schutzregeln (Entwurf)

Die folgenden Kriterien werden als Compilerdiagnosen und Solution-Architekturtests
abgesichert. Vor neuen Regel-IDs sind die vorhandenen TKE001–TKE024-Regeln zu prüfen.

| Schutzbereich | Prüfbares Kriterium |
|---|---|
| Friend-Zugriff | Kein `InternalsVisibleTo`-Item, Assemblyattribut oder generierter Friend-Eintrag in TKE-Assemblies |
| Game-Projekte | CyA und weitere Games haben nur eine direkte Engine-`ProjectReference`: `TKingEngine.API` |
| Game-Quelltext | Kein Namespace-/Symbolzugriff auf `TKingEngine.Root`, `TKE.Modules`, `TKE.Composition`, `TKE.Core`, `TKE.Graphics`, `TKE.Infrastructure`, `TKE.Internal` oder `TKE.Mathematics` |
| Root | Keine direkten ProjectReferences oder Type-Symbolzugriffe auf Module-, Graphics- oder Infrastructure-Implementierungen |
| Composition | Keine ProjectReference/Type-Symbol-/Namespace-Nutzung von Graphics oder Infrastructure; Modulzugriff nur über festgelegte Integration Contracts |
| Module-Owner | Cross-Module-Nutzung nur über provider-owned Contracts mit passender Provider-/Consumer-Policy; keine direkte fremde Modulklasse |
| Graphics | Keine Abhängigkeit auf Infrastructure, Modules, Composition oder Root; nur abstrahierte GPU-/Presentation-Verträge |
| Infrastructure | Keine Vulkan-/Silk.NET-Typen außerhalb des Infrastructure-Assemblies; Backendimplementierungen bleiben internal |
| Public Surface | Public Module-/Graphics-/Infrastructure-Typen müssen in einer geprüften Contract-Allowlist stehen; konkrete Implementierungen werden abgewiesen |
| `TKE.Internal` | Public CLR-Typen müssen als interner Engine-Vertrag gekennzeichnet sein und Provider/Consumer dokumentieren; keine Runtime-/Composition-Implementierungen |
| Sichtbarkeit | Neue oder erweiterte `public`- und `internal`-Deklarationen benötigen dokumentierten Owner und erlaubten Consumer; private bleibt Implementierungsstandard |
| Referenzgraph | Projektverweise und tatsächliche Symbolverwendung werden getrennt geprüft, damit transitive Referenzen keine unzulässige Richtung verdecken |

### Abweichungen der bestehenden Keeper-Regeln

- `TKE014` erlaubt aktuell Game-Referenzen auf `TKingEngine.Mathematics` und den Typ
  `TKingEngine.Root.EngineIgniter` (verifiziert in `ArchitectureBoundaryAnalyzer`:
  Whitelist `API`/`Mathematics` plus Einzelfall `Root.EngineIgniter` in
  `AnalyzeGameReference` und `AnalyzeGameReferences`); beides widerspricht der
  geforderten API-only-Grenze.
- Die Game-Referenz-Architekturtests (`CyA.Test/Architecture/EngineReferenceBoundaryTests`)
  erwarten aktuell `API`, `Keeper`, `Mathematics` und `Root` als zulässige
  ProjectReferences; sie müssen auf `API` (+ Keeper als Analyzer) verschlankt werden.
- `TKE006` behandelt `TKingEngine.Mathematics` derzeit als erlaubten öffentlichen
  Signaturtyp der API (verifiziert: `IsAllowedPublicApiType` nimmt die Assembly
  `TKingEngine.Mathematics` explizit auf). Das muss zusammen mit der Geometrie-
  entscheidung (4.3 A7) geändert werden.
- `TKE019` verbietet in der aktuellen Tabelle für `Composition` nur `Root` und
  `Assets`; die Graphics-/Infrastructure-Kanten (und die offene Core-/Modules-Frage)
  sind nicht gesperrt. Für `Modules` verbietet sie nur `Root`/`Assets`; für `Root`
  sind `Core`, `Graphics` und `Modules` gesperrt, `Infrastructure`/`Internal` aber
  erlaubt (Logger-Kante, Abschnitt 2). Der Projektgraph-Test
  `DirectProjectReferencesFollowTheEngineLayerGraph` führt eine erlaubte
  Referenz-Liste, die noch die alten Kanten (`Root → Assets`, `Composition →
  Graphics/Infrastructure`) zulässt und die Ziellinie deshalb nicht erzwingt —
  Allowlist-Tests müssen auf die verbindliche Linie umgestellt werden.
- `TKE.Modules.csproj` referenziert Infrastructure direkt und Module importiert derzeit
  Infrastructure-Serviceverträge. Das widerspricht einer streng linearen
  `Modules → Graphics → Infrastructure`-Kette, sofern die vorgesehenen Module-Contracts
  diese Backend-Integration nicht ausdrücklich als kontrollierte Ausnahme festlegen
  (Entscheidungsfrage, Abschnitt 8).
- `KeeperArchitectureTests` enthält eine explizite, nichtleere IVT-Allowlist. Sie ist
  nach `f9643cd` bereits Soll-Ist-Brüchig (Actual = leer) und muss durch eine
  Leerheitsprüfung ersetzt werden; eine neue Allowlist wäre redundant und würde das
  Verbot nicht dauerhaft durchsetzen. Der Test ist erst wieder lauffähig, wenn die
  Solution kompiliert.
- `AGENTS.md` (Repository-Wurzel) beschreibt noch den alten Zustand: `Composition`
  "may reference Modules, Core, Graphics, Infrastructure, Internal, and API" sowie
  "Use `InternalsVisibleTo` deliberately". Beides widerspricht der Zielarchitektur
  und muss nach der Entscheidungsphase aktualisiert werden (Doku-Änderung, separate
  Freigabe).

Für die Public-Surface-Prüfung ist zuerst zu prüfen, ob bestehende Policies wie
`ModuleContractPolicyAttribute`, `TKE006` und `TKE019` die Absicht bereits abdecken.
Ein zusätzliches Marker-Attribut für TKE.Internal-Verträge darf nur eingeführt werden,
wenn diese vorhandenen Metadaten nachweislich keine prüfbare Contract-Klassifikation
ermöglichen.

## 7. Contract-Migrationsplan

Ausgangslage (verifiziert): Die Friend-Items sind bereits entfernt (`f9643cd`); die
Solution ist bis zur Contract-Migration nicht baubar (260 `CS0122`-Fehler, Inventar in
4.2.1). Der Plan ist deshalb contract-first umgestellt: Zuerst Verträge freigeben, dann
Call-Sites, dann der Rest. Die Reihenfolge 1–8 bleibt sinngemäß, Step 1 und 7 sind
bereits teilweise erledigt:

1. Baseline sichern: IVT-Bestand (erledigt: Inventar 4.1/4.2.1), Projektverweise
   (erledigt: Abschnitt 2), `using`-Direktiven und Public-Surface-Inventar je Contract.
2. Cross-Assembly-Zugriffe nach Owner gruppieren und jeden Zieltyp als Vertrag,
   Übergabedaten oder Implementierung klassifizieren (Cluster in 4.2/4.2.1).
3. Owner-seitige Contracts in `TKE.Internal` bzw. die zulässige Modul-Integrationsoberfläche
   entwerfen (Vorschläge 4.3 A1–A10); Entscheidungen aus Abschnitt 8 einholen;
   `TKE.Internal` darf nicht von Graphics oder Infrastructure abhängig werden.
4. Implementierungen in den Owner-Assemblies halten und die Call-Sites auf Contracts
   umstellen. Lifecycle- und Composition-Reihenfolge bleibt unverändert. Sichtbarkeit
   wird bewusst je Contract gehoben (A1: Attribute; A2: Modul-Entries/Verträge;
   A3: Backend-Verträge; A5: Internal-Verträge + Core-Factory-Entry).
5. API-Datenobjekte mit Engine-Mutationen auftrennen (4.3 A6); öffentliche Shader-
   Verträge bleiben Interfaces, Runtime-Artefakte gehören in die Modulimplementierung.
6. CyA auf API-only umstellen und den separaten Host etablieren; Root-/Mathematics-
   Projekt- und `using`-Abhängigkeiten aus CyA entfernen (4.3 A7 entscheidet die
   Mathematik-Frage dafür).
7. Restliche Friend-Reste entfernen: das handgeschriebene IVT-Assembly-Attribut in
   `InfrastructureConfigurationVisibility.cs` (erst mit A3) und alle Testzugriffe über
   öffentliche Verträge/Verhalten neu formulieren (4.3 A10, `TKingEngine.Test`).
8. Keeper-Regeln ergänzen/validieren (Abschnitt 6), danach TKE-Solution, CyA und Host
   bauen und testen.

## 8. Noch offene Punkte vor der Umsetzung

Die Fragen sind mit den Signaturen aus 4.3 hinterlegt; die Entscheidungen bleiben offen.

- **Composition-Integrationsoberfläche (4.3 A2/A4):** Welche genaue Oberfläche soll
  `TKE.Modules` anbieten, ohne eine zentrale Modulverantwortung zu erzeugen? Der Entwurf
  setzt owner-owned Modulbeiträge voraus: jedes Modul stellt seine eigene registrierbare
  Funktionalität bereit; Composition entscheidet Reihenfolge und Lifecycle, der Adapter
  aggregiert nur. Zu bestätigen: Modul-Entries (A2) + öffentliche Modul-Verträge statt
  konkretener `EngineModules`-Zugriffe.
- **Core-Lifecycle-/Loop-Contracts (4.3 A5):** Welche Contracts kann Composition über
  `TKE.Internal` konsumieren, ohne eine direkte Core-Implementierungsabhängigkeit oder
  Verantwortungsverschiebung? Zu bestätigen: `IEngineRuntimeFactory`/
  `IEngineOrchestratorContract`/`IEngineLoopContract` mit Core als Provider und dem
  public static Entry `EngineRuntimeFactory`. Teilentscheidung: Owner von
  `EngineDiagnosticsSink`/`EngineDiagnosticsStore` (derzeit Implementierung in
  `TKE.Internal`, 4.2.1).
- **Modul-Instanziierung (4.3 A2):** Welche Modulbeiträge ersetzen die konkrete
  Instanziierung in `ModuleRegistration`, ohne `TKE.Modules` zum zentralen Modul-Host zu
  machen? Zu bestätigen: ein public Creation-Entry pro Modul (`XModuleEntry.Create`),
  Modulklassen bleiben internal.
- **Infrastructure-Services pro Modul (4.3 A3):** Bestätigung des
  `IBackendServiceRegistrar`-Vertrags (Core, public) mit Aufruf in der bestehenden
  Service-Registrationsphase; Modul erzeugt und registriert seine eigenen Backend-
  Services. Zusätzlich: `I*BackendServices`-Verträge public in Infrastructure +
  Vertragsfähigkeit ihrer Rückgabetypen (`IWindowBackendResolver` etc.) im
  Einzelfall prüfen.
- **`Modules → Infrastructure` (offene Kante):** Ist diese Kante in der verbindlichen
  Kette generell verboten, oder darf jedes betroffene Modul eine explizite
  Infrastructure-Integration über einen owner-seitigen Contract erhalten? Eine
  Grafik-Factory allein darf diese offene Kante nicht verschleiern. Hinweis: A3
  entzieht Composition den Infrastructure-Zugriff, die Modul-seitige Kante bleibt aber
  bestehen (z. B. `WindowModule` → Window-Backend).
- **Referenzentfernungen aus `fe06dd3`:** Bestätigung, dass die Entfernung
  `Composition → Graphics` und `Root → Assets` bestehen bleibt (beide sind committet).
  Sie sind noch nicht wirkungsvoll, solange Composition Graphics-Typen transitiv
  importiert (`GraphicsExtent2D` in `EngineCompositionBuilder`) und Root
  Infrastructure/Internal direkt referenziert (`EngineLoggingFactory` →
  `Infrastructure.Logger.Console`). Root-Frage: Kante behalten (minimal begründet),
  Logger-Baseline hinter einen Vertrag heben oder Verantwortlichkeit verschieben —
  Verschiebung ohne ausdrückliche Abstimmung unzulässig.
- **Mathematik (4.3 A7):** Entscheidung M1/M2 inkl. Teilfrage `Vec2F<double>`; danach
  Umstellung von TKE006/TKE014 und der Game-Referenz-Architekturtests.
- **`TKE.Internal → TKE.API` (4.3 A8):** Entscheidung I1/I2. Empfehlung I1
  (einseitige, nicht exponierende Abhängigkeit), abgesichert durch TKE006/TKE014.
- **Interne Tests:** Wie werden interne Tests ersetzt, insbesondere Reflection-Tests für
  interne Klassen, ohne Friend-Zugriff oder einen gleichwertigen Compile-Zugriff-Bypass?
  Betroffen: `TKingEngine.Test` (verwendet interne Typen aller Assemblies, u. a.
  `typeof(ConfigModule)`) und `CyA.Test` (4.3 A10: `AtlasPacker`,
  `ChunkModelMeshBuilder`, `CyAGraphicsSettings`).
- **`AGENTS.md`-Abgleich (neu):** Das Repository-`AGENTS.md` beschreibt noch die alte
  Architektur (Composition darf Graphics referenzieren; "Use InternalsVisibleTo
  deliberately"). Nach der Entscheidungsphase ist es zu aktualisieren — als
  eigenständige Doku-Änderung mit separater Freigabe.

> **Entscheidungsschranke:** Erst nach fachlicher Bestätigung dieser Contract-Grenzen
> beginnt die erneute Implementierung. Bis dahin bleiben Lifecycle und Runtime
> unverändert. Der Zwischenstand ist bewusst nicht buildbar (IVT-Entzug ohne
> Contract-Migration, 4.2.1); ein Rollback ist ausdrücklich kein Mittelweg, sondern
> nur durch ausdrückliche Anweisung.
