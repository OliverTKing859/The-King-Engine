---
Datum: 19.12.2026
Status: Entwurf – vor Implementierung zu prüfen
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

`TKE.Internal` stellt schmale Engine-Verträge für die notwendigen Grenzen bereit.
Eine `ProjectReference` auf `TKE.Internal` ist ausschließlich für Engine-Assemblies
zulässig; sie ist für Games und Launcher/Hosts nicht zulässig.

### Baseline-Abweichungen im bestehenden Projektgraphen

Der Projektgraph bei `HEAD` ist noch nicht diese Ziellinie. Die maßgeblichen direkten
Referenzen vor den aktuell uncommitteten Projektdateiänderungen sind:

| Projekt | Direkte TKE-Projektverweise (Bestand) |
|---|---|
| `TKE.Root` | API, Assets, Composition, Infrastructure, Internal |
| `TKE.Composition` | API, Core, Graphics, Infrastructure, Internal, Modules |
| `TKE.Modules` | API, Core, Graphics, Infrastructure, Internal |
| `TKE.Graphics` | Internal, Mathematics |
| `TKE.Infrastructure` | Graphics, Internal |
| `TKE.Core` | API, Internal |
| `TKE.Internal` | API, Mathematics |
| `TKE.API` | Mathematics |

Damit sind insbesondere `Root → Assets/Infrastructure/Internal` sowie
`Composition → Core/Graphics/Infrastructure` und `Modules → Infrastructure` gegen die
vorgegebene Linie zu prüfen.
`Core`, `Assets`, `API`, `Mathematics` und `Internal` sind unterstützende Knoten und
brauchen vor Änderungen eine explizite Zuordnung; sie dürfen nicht stillschweigend aus
dem Graphen entfernt werden.

Für die Ziellinie sind `Root → Composition` und `Composition → Module` die oberen
Integrationskanten. Der `Root → API`-Verweis kann für den IGame-Einstieg notwendig sein;
`Root → Infrastructure/Internal` ist dagegen gesondert zu begründen und darf nicht als
Zugriff auf deren Implementierungen dienen. Die bestehende `Composition → Core`-Kante ist
ebenfalls offen, solange keine freigegebenen Runtime-Contracts benannt sind.

Die Aussage „API und Internal strikt getrennt“ benötigt ebenfalls eine präzise
Referenzregel: Der Bestand hat `TKE.Internal → TKE.API`. Der Entwurf verlangt mindestens,
dass keine API-Signatur `TKE.Internal` exponiert und keine Internal-Vertragsoberfläche
in Game-Projekten sichtbar wird. Ob auch die bestehende einseitige Projektabhängigkeit
`Internal → API` entfernt werden muss, ist vor der Contract-Migration zu entscheiden.

Transitive MSBuild-Referenzen sind niemals eine Erlaubnis, fremde Layer-Typen im
Quelltext zu verwenden.

### Aktueller Working Tree

Der aktuelle Working Tree enthält zusätzlich folgende, noch uncommittete Projektdateiänderungen:

| Datei | Änderung | noch vorhandener Widerspruch |
|---|---|---|
| `TKingEngine.Composition.csproj` | direkte ProjectReference auf `TKingEngine.Graphics` entfernt; aktueller Diff enthält außerdem einen UTF-8-BOM am Dateianfang | `EngineCompositionBuilder.cs` importiert weiterhin `TKingEngine.Graphics.Primitives` und verwendet `GraphicsExtent2D`; das Entfernen der direkten Referenz allein entfernt den Graphics-Symbolzugriff nicht. `Composition` referenziert weiterhin `Infrastructure` direkt. |
| `TKingEngine.Root.csproj` | direkte ProjectReference auf `TKingEngine.Assets` entfernt | Root referenziert weiterhin `Infrastructure` und `Internal`; `EngineLoggingFactory.cs` verwendet `TKingEngine.Infrastructure.Logger.Console`. |
| `CyA.csproj` (separates Repository) | direkte ProjectReference auf `TKingEngine.Root` entfernt | `CyA/Program.cs` verwendet weiterhin `using TKingEngine.Root` und `EngineIgniter.Ignite(...)`; Root wurde also noch nicht durch einen Host ersetzt. Mathematics bleibt direkt referenziert. |

Diese Änderungen sind Bestandteile des aktuellen Zustands und werden durch diesen Entwurf
weder zurückgenommen noch als abgeschlossene Architekturkorrektur behandelt. Nach Wegfall
der Root-Referenz ist der Game-Start derzeit inkonsistent und muss später mit dem
vereinbarten Host-Vertrag abgeglichen werden.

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

Die aktuelle Basis enthält folgende Deklarationen:

| Assembly | Freigegebene Assemblies |
|---|---|
| `TKingEngine.API` | Modules, Root, Test |
| `TKingEngine.Core` | Modules, Composition, Test |
| `TKingEngine.Graphics` | Modules, Composition, Infrastructure, Root, Test |
| `TKingEngine.Infrastructure` | Root, Modules, Test; zusätzlich Assemblyattribut für Composition |
| `TKingEngine.Internal` | Graphics, Infrastructure, Core, Composition, Modules, Root, Test |
| `TKingEngine.Modules` | Composition, Root, Test |
| `TKingEngine.Composition` | Root, Test |
| `TKingEngine.Root` | Test |

`CyA.csproj` deklariert zusätzlich `InternalsVisibleTo` für `CyA.Test`. Da die
Workspace-Solution beide Projekte enthält, ist diese Deklaration im Scope der
vollständigen Workspace-Prüfung ebenfalls zu behandeln, sofern die Teststrategie keinen
anderen explizit genehmigten Vertrag vorsieht.

`KeeperArchitectureTests.InternalsVisibleToEntriesMatchTheReviewedAssemblyAllowlist`
prüft derzeit noch eine nichtleere Allowlist. Diese Regel muss auf „keine Einträge“
umgestellt werden; Testzugriffe, die aktuell auf Friend-Sichtbarkeit beruhen, werden
einzeln inventarisiert und auf öffentlich beobachtbare Verträge/Verhalten umgestellt.
Auch `CyA.Test` verwendet derzeit ein eigenes Friend-Item; falls die Regel wirklich die
gesamte Workspace-Solution umfasst, ist das kein zulässiger Sonderfall.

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

## 5. CyA und Startintegration

`CyA.csproj` darf als Game-Projekt ausschließlich `TKingEngine.API` direkt referenzieren.
`using TKingEngine.Root`, `using TKingEngine.Mathematics` und alle weiteren
TKE-Namespaces außerhalb von `TKingEngine.API` sind dort unzulässig.

Ist-Zustand im aktuellen Workspace: Die uncommittete Änderung an `CyA.csproj` hat die
direkte Root-ProjectReference bereits entfernt; `Program.cs` importiert aber weiterhin
`TKingEngine.Root` und ruft `EngineIgniter.Ignite` auf. Das Game-Projekt ist damit noch
nicht über einen Host integriert. `TKE.Mathematics` bleibt als direkte Referenz bestehen,
und `CyAGame.cs` importiert weiterhin die Mathematik-Namespaces.

Der Start erfolgt über einen separaten Launcher/Host:

```text
CyA.Game ──► TKE.API
CyA.Launcher/Host ──► TKE.Root + CyA.Game
```

Der Launcher ist eine Startintegration, kein Spielprojekt. Er darf keine internen Typen
in die Compile-Fläche des Game-Projekts durch transitive Referenzen durchreichen. Der
Game-Typ implementiert nur den vorhandenen API-Gamevertrag; Root/Ignition bleibt im Host.

CyA.Test ist separat zu prüfen: Tests auf interne Game-Implementierungen dürfen nicht
durch `InternalsVisibleTo` legitimiert werden. Sie sind auf öffentlich beobachtbares
Verhalten/API-Verträge umzustellen.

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
  `TKingEngine.Root.EngineIgniter`; beides widerspricht der geforderten API-only-Grenze.
- Die Game-Referenz-Architekturtests erwarten aktuell `Root` und `Mathematics` als
  zulässige ProjectReferences.
- `TKE006` behandelt `TKingEngine.Mathematics` derzeit als erlaubten öffentlichen
  Signaturtyp der API. Das muss zusammen mit der Geometrieentscheidung geändert werden.
- `TKE019` verbietet in der aktuellen Tabelle nicht die Graphics-/Infrastructure-Kanten
  von Composition; ein Projektgraph-Test deckt die direkten Verweise ebenfalls nicht
  vollständig gegen die neue Ziellinie ab.
- `TKE.Modules.csproj` referenziert Infrastructure direkt und Module importiert derzeit
  Infrastructure-Serviceverträge. Das widerspricht einer streng linearen
  `Modules → Graphics → Infrastructure`-Kette, sofern die vorgesehenen Module-Contracts
  diese Backend-Integration nicht ausdrücklich als kontrollierte Ausnahme festlegen.
- `KeeperArchitectureTests` enthält eine explizite, nichtleere IVT-Allowlist. Sie muss
  durch eine Leerheitsprüfung ersetzt werden; eine neue Allowlist wäre redundant und
  würde das Verbot nicht dauerhaft durchsetzen.

Für die Public-Surface-Prüfung ist zuerst zu prüfen, ob bestehende Policies wie
`ModuleContractPolicyAttribute`, `TKE006` und `TKE019` die Absicht bereits abdecken.
Ein zusätzliches Marker-Attribut für TKE.Internal-Verträge darf nur eingeführt werden,
wenn diese vorhandenen Metadaten nachweislich keine prüfbare Contract-Klassifikation
ermöglichen.

## 7. Contract-Migrationsplan

1. Baseline sichern: `InternalsVisibleTo`, alle Projektverweise, `using`-Direktiven,
   Friend-ermöglichte Symbole und Public-Surface-Inventar.
2. Cross-Assembly-Zugriffe nach Owner gruppieren und jeden Zieltyp als Vertrag,
   Übergabedaten oder Implementierung klassifizieren.
3. Owner-seitige Contracts in `TKE.Internal` bzw. die zulässige Modul-Integrationsoberfläche
   entwerfen; `TKE.Internal` darf nicht von Graphics oder Infrastructure abhängig werden.
4. Implementierungen in den Owner-Assemblies halten und die Call-Sites auf Contracts
   umstellen. Lifecycle- und Composition-Reihenfolge bleibt unverändert.
5. API-Datenobjekte mit Engine-Mutationen auftrennen; öffentliche Shader-Verträge bleiben
   Interfaces, Runtime-Artefakte gehören in die Modulimplementierung.
6. CyA auf API-only umstellen und den separaten Host etablieren; Root-/Mathematics-
   Projekt- und `using`-Abhängigkeiten aus CyA entfernen.
7. Erst dann alle TKE-Friend-Einträge entfernen und Testzugriffe über öffentliche
   Verträge/Verhalten neu formulieren.
8. Keeper-Regeln ergänzen/validieren, danach TKE-Solution, CyA und Host bauen und testen.

## 8. Noch offene Punkte vor der Umsetzung

- Welche genaue Composition-seitige Integrationsoberfläche soll `TKE.Modules` anbieten,
  ohne eine zentrale Modulverantwortung zu erzeugen? Der Entwurf setzt owner-owned
  Modulbeiträge voraus: jedes Modul stellt seine eigene registrierbare Funktionalität
  bereit; Composition entscheidet Reihenfolge und Lifecycle, der Adapter aggregiert nur.
- Welche Core-Lifecycle-/Loop-Contracts kann Composition über `TKE.Internal` konsumieren,
  ohne eine direkte Core-Implementierungsabhängigkeit oder Verantwortungsverschiebung?
- Welche Modulbeiträge ersetzen die aktuelle konkrete Instanziierung in
  `ModuleRegistration`, ohne `TKE.Modules` zu einem zentralen Modul-Host zu machen?
- Wie stellt jedes Modul seine Infrastructure-Services selbst bereit, während Composition
  nur die owner-owned Registration Contracts aufruft?
- Ist `Modules → Infrastructure` in der verbindlichen Kette generell verboten, oder darf
  jedes betroffene Modul eine explizite Infrastructure-Integration über einen
  owner-seitigen Contract erhalten? Eine Grafik-Factory allein darf diese offene Kante
  nicht verschleiern.
- Soll die uncommittete Entfernung `Composition → Graphics` und `Root → Assets` im
  aktuellen Working Tree bestehen bleiben? Diese Entfernungen sind nicht ausreichend,
  solange Composition Graphics-Typen importiert und Root Infrastructure/Internal direkt
  referenziert.
- Wie werden API-Geometrietypen von `TKE.Mathematics` entkoppelt? Der Game-only-Grundsatz
  lässt keine direkte Mathematics-Ausnahme zu.
- Muss `TKE.Internal → TKE.API` als ProjectReference aufgehoben werden, oder bedeutet
  „strikt getrennt“ eine einseitige, nicht exponierende Abhängigkeit? Diese Entscheidung
  muss an den konkreten Contract-Signaturen getroffen werden, nicht pauschal.
- Wie werden interne Tests ersetzt, insbesondere Reflection-Tests für interne Klassen,
  ohne Friend-Zugriff oder einen gleichwertigen Compile-Zugriff-Bypass?

> **Entscheidungsschranke:** Erst nach fachlicher Bestätigung dieser Contract-Grenzen
> beginnt die erneute Implementierung. Bis dahin bleiben Lifecycle und Runtime unverändert.
