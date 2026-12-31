---
Datum: 15.12.2026
Aktualisiert: 18.12.2026
Siehe auch:
  - "[[Engine Architektur]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Lifecycle]]"
  - "[[Engine Module Lifecycle]]"
  - "[[Engine Schichtensystem]]"
  - "[[Engine Threading]]"
Tags:
  - Documentation
  - Engine
  - TKE
  - Keeper
  - Architecture
Architektur: "6.0"
---

# 🛡️ TKE Engine Keeper

## 🧭 Überblick

Der **TKE.Keeper** ist der Architektur-Schutz der TKingEngine. Er prüft Architekturgrenzen und meldet Verletzungen als **Compiler-Fehler**, nicht als Laufzeitfehler und nicht als Style-Hinweis.

> **Der Keeper ist kein Code-Style-Checker.** Er schützt die strukturelle Integrität der Engine gegen Fehlentwicklungen, die zwar kompilieren und laufen, aber Verantwortlichkeiten, Schichtgrenzen oder Ownership unterlaufen.

Er ist ein **Build-Werkzeug**, keine Runtime-Assembly. Die Engine-Runtime kennt den Keeper nicht und benötigt ihn nicht.

Dieses Dokument ist die **konkrete Referenz aller TKE-Architekturdiagnosen**. Die allgemeine Architekturübersicht beschreibt nur das Konzept; die Regelnummern und ihre Details stehen ausschließlich hier.

---

# ⚙️ Durchsetzungsmechanismen

Eine Architekturregel kann durch verschiedene Mechanismen abgesichert sein. Der Mechanismus bestimmt, **wann** ein Verstoß sichtbar wird.

| Mechanismus | Wirkung | Sichtbarkeit |
|---|---|---|
| 🛡️ **Roslyn-Analyzer** | statische Analyse während der Kompilierung | Compiler-Fehler, Severity `Error`, blockiert den Build |
| 🧪 **Architekturtest** | Prüfung von Assembly-Graphen, Namespaces und Strukturen | Test-Fehler |
| 🏃 **Runtime-Prüfung** | Prüfung am Operationspunkt | Laufzeitfehler (`ThreadAffinityException`, `InvalidOperationException`) |
| 🧊 **Zurückgestellt** | bewusst nicht implementiert | keine Durchsetzung |

### 🧱 Die drei Analyzers

| Analyzer | Datei | Prüft |
|---|---|---|
| 📦 **Modulgrenzen** | `TKingEngine.Keeper/ModuleBoundaryAnalyzer.cs` | Modul-zu-Modul-Referenzen, Root-Zugriff, Root-Freigabe, Lifecycle-Vollständigkeit |
| 🧩 **Architekturgrenzen** | `TKingEngine.Keeper/ArchitectureBoundaryAnalyzer.cs` | Facade-Grenzen, API-Leak, Contract-Kontexte, Worker-Scheduling, Spielgrenzen, Backend-Isolation, fremde Freigabe |
| 🔀 **Schicht-Konkordanz** | `TKingEngine.Keeper/LayerConcordanceAnalyzer.cs` | Schicht-Abhängigkeitsrichtung (Assembly-Identität), Namespace-Besitz pro Assembly |

### 🔌 Einbindung

Der Keeper ist als Analyzer in die Vertragsschicht, die internen Verträge, die Composition, die Kernschichten, die Infrastruktur, die Module und die Kompositionswurzel eingebunden:

```text
TKingEngine.API.csproj            → OutputItemType="Analyzer"
TKingEngine.Internal.csproj       → OutputItemType="Analyzer"
TKingEngine.Composition.csproj    → OutputItemType="Analyzer"
TKingEngine.Core.csproj           → OutputItemType="Analyzer"
TKingEngine.Neutral.csproj        → OutputItemType="Analyzer"
TKingEngine.Infrastructure.csproj → OutputItemType="Analyzer"
TKingEngine.Modules.csproj        → OutputItemType="Analyzer"
TKingEngine.Root.csproj           → OutputItemType="Analyzer"
```

> ⚠️ **Versionierung:** Die Roslyn-Paketversion des Keepers muss zur Compiler-Version des installierten SDKs passen. Eine neuere Analyzer-Assembly als der laufende Compiler wird vom Build stillschweigend übersprungen (`CS9057`) – damit würden alle Keeper-Regeln ausgesetzt, ohne dass ein Fehler erscheint.

Die Vertragsschicht packt den Keeper zusätzlich als `analyzers/dotnet/cs` im NuGet-Paket. Damit erhält ein externer Consumer dieselbe Build-Grenze wie die Engine selbst.

### 🎯 Prüfbereiche pro Assembly

| Assembly | Geprüfte Regeln |
|---|---|
| 🗝️ `TKingEngine.API` | öffentliche Signaturen, Backend-Leak, Schichtrichtung, Namespace-Besitz |
| 🔒 `TKingEngine.Internal` | Schichtrichtung, Namespace-Besitz |
| 📜 `TKingEngine.Composition` | Backend-Leak, Schichtrichtung, Namespace-Besitz |
| 🧠 `TKingEngine.Core` | Backend-Leak, Schichtrichtung, Namespace-Besitz |
| 🖌️ `TKingEngine.Neutral` | Backend-Leak, Schichtrichtung, Namespace-Besitz |
| 🛠️ `TKingEngine.Infrastructure` | Schichtrichtung, Namespace-Besitz |
| 📦 `TKingEngine.Modules` | Modulgrenzen, Facade-Grenzen, Facade-Ownership, Modul-/Backend-Contract-Auflösung, fremde Freigabe, Worker-Scheduling, Backend-Leak, Schichtrichtung, Namespace-Besitz |
| 🚀 `TKingEngine.Root` | Root-Zugriff, Root-Freigabe, Service-Contract-Registrierung, Backend-Leak, Namespace-Besitz |
| 🎮 Nicht-Engine-Assemblys (Spiel) | Spielgrenzen inkl. Projektreferenzen, Backend-Leak |

---

# 📋 Regelregister

| ID | Regelname | Mechanismus | Status |
|---|---|---|---|
| **TKE001** | Keine konkreten Peer-Modulabhängigkeiten | Analyzer | Implementiert |
| **TKE002** | Root-Modulzugriff nur im Registrierungsbereich | Analyzer | Implementiert |
| **TKE003** | Root gibt keine Modulressourcen frei | Analyzer | Implementiert |
| **TKE004** | Vollständiger Modul-Lifecycle | Analyzer | Implementiert |
| **TKE005** | Facades beenden keine Modul-Lifetime | Analyzer + Architekturtest | Implementiert |
| **TKE006** | Öffentliche API exponiert keine Implementierungstypen | Analyzer | Implementiert |
| **TKE007** | Modul- und Backend-Contracts nutzen den richtigen Context | Analyzer + Metadaten | Implementiert |
| **TKE008** | Thread-Affinität am Operationspunkt | Runtime-Prüfung + Tests | Implementiert |
| **TKE009** | Anforderungen bestimmen die Modulkomposition | — | Zurückgestellt |
| **TKE010** | Modul-Hintergrundarbeit nutzt den Worker-Contract | Analyzer + Tests | Implementiert |
| **TKE011** | Sichtbarkeits-Freigaben folgen einer Allowlist | Architekturtest | Implementiert |
| **TKE012** | Jedes Modul besitzt Manager und Facade | Architekturtest | Implementiert |
| **TKE013** | API-Verträge werden nur durch Facades implementiert | Analyzer + Architekturtest | Implementiert |
| **TKE014** | Spiele verwenden nur API, Mathematics und den Einstieg | Analyzer + Projektreferenzprüfung | Implementiert |
| **TKE015** | Backend-Technologien bleiben in der Infrastruktur | Analyzer + Architekturtest | Implementiert |
| **TKE016** | Integrationen folgen dem gemeinsamen Muster | Architekturtest + Konvention | Implementiert |
| **TKE017** | Vertragsschicht und Infrastruktur hängen nicht von Core ab | Architekturtest | Implementiert |
| **TKE018** | Nur der Eigentümer gibt Ressourcen frei | Analyzer + Ownership-Tests | Implementiert |
| **TKE019** | Schicht-Abhängigkeitsrichtung folgt dem Schichtensystem | Analyzer | Implementiert |
| **TKE020** | Namespaces gehören zur besitzenden Assembly | Analyzer + begründete Brücken-Ratchet | Implementiert |
| **TKE021** | Dokumentationsprojekt enthält keinen Quellcode | Architekturtest | Implementiert |
| **TKE022** | Keeper trägt keine Engine-Abhängigkeit | Architekturtest | Implementiert |
| **TKE023** | Mathematics ist abhängigheitsfrei | Architekturtest | Implementiert |
| **TKE050** | Pro Quelle genau ein Top-Level-Typ | Analyzer | Implementiert |

> **Die IDs sind nicht lückenlos.** Zwischen Register und Compiler-Diagnose wird unterschieden: TKE008, TKE011, TKE012, TKE016 und TKE017 sind Regeln **ohne Compiler-Diagnose**, TKE009 ist zurückgestellt.

---

# 📦 Modulgrenzen

## 🛡️ TKE001 — Peer-Modulzugriffe sind explizit

**Schutzabsicht**
Ein Modul darf konkrete Peer-Module nur über `IModuleContext` beziehen und muss sie als Lifecycle-Abhängigkeiten in `IModule.Dependencies` deklarieren. Provider-owned Modulverträge werden ebenfalls über `IModuleContext` bezogen, nicht über den Backend-Service-Kontext.

**Erkannte Verletzung**
Ein Modul referenziert einen fremden Modultyp außerhalb eines `IModuleContext.Get<T>()`-Zugriffs mit deklarierter Dependency oder verwendet einen Modulvertrag, ohne als Consumer in dessen `ModuleContractPolicyAttribute` aufgeführt zu sein.

**Warum problematisch**
Direkte Implementierungsabhängigkeiten unterlaufen die Modulgrenzen. Eine Änderung innerhalb der fremden Domäne beeinflusst andere Module unerwartet. Zirkuläre Abhängigkeiten und Ownership-Fragen entstehen, und ein Modul kann über einen konkreten Typ die Lifetime eines Schwestermoduls erreichen.

**Beispiel**

```csharp
// Verboten: Backend-Service-Kontext wird als Modul-Locator missbraucht.
var window = services.Get<WindowModule>();

// Verboten: direkter Typ aus einer fremden Domäne.
internal sealed class InputManager(WindowManager manager) { }
```

**Korrekte Vorgehensweise**

```csharp
// Erlaubt: Input deklariert Window als Lifecycle-Prerequisite und bezieht es über ModuleContext.
var window = modules.Get<WindowModule>();

// Oder: Input verwendet ein provider-owned Modul-API-Contract.
var window = modules.GetContract<IWindowInputContract>();
```

Der Vertrag ist mit Provider und erlaubten Consumern deklariert:

```csharp
    [ModuleContractPolicy("Window", "Input")]
    internal interface IWindowInputContract { /* ... */ }
```

**Technische Durchsetzung**
`ModuleBoundaryAnalyzer` bestimmt die owning Moduldomäne über Namespace-Zuordnung und `IModule`. Konkrete Peer-Typen sind nur in `IModuleContext.Get<T>()` mit passendem Eintrag in `IModule.Dependencies` erlaubt; Modulverträge benötigen die Provider-/Consumer-Policy. Meldet `TKE001` mit Severity `Error`. Geprüft durch konkrete Peer-Referenz-, deklarierte Context-Dependency- und Modulvertragstests.

---

## 🛡️ TKE002 — Root referenziert keine Module

**Schutzabsicht**
Root besitzt keinen direkten Zugriff auf das Modules-Projekt. Es startet die Composition-Schicht; ausschließlich Composition registriert und instanziiert Module.

**Erkannte Verletzung**
Quellcode in `TKingEngine.Root` referenziert ein Modul oder einen Modul-owned Typ. Es gibt in Root keine Registrierungsausnahme.

**Warum problematisch**
Die Wurzel wird zum direkten Konsumenten von Modulinternals. Damit übernimmt sie Verantwortung, die nicht ihre ist, und die Komposition wird von konkreten Implementierungen abhängig statt von Verträgen.

**Beispiel**

```csharp
// Verboten: Root greift in eine Modulimplementierung hinein.
modules.Renderer.Manager.AttachDiagnosticsSink(sink);

// Verboten: Root referenziert einen konkreten Modul-Typ.
GraphicsModule graphics = new GraphicsModule(logger);
```

**Korrekte Vorgehensweise**
Composition erzeugt Module und registriert sie beim Core-Orchestrator. Backend-Dienste werden getrennt über den Service-Registrar bereitgestellt:

```csharp
orchestrator.Register(renderer);
services.TryGet<IEngineDiagnosticsSink>(out IEngineDiagnosticsSink sink);
```

Die Composition-Assembly enthält den konkreten Registrar. Root sieht ausschließlich deren Einstiegs-/Build-Oberfläche und keine Module-Implementierungen.

**Technische Durchsetzung**
`ModuleBoundaryAnalyzer` meldet konkrete Modulreferenzen in Root als `TKE002`; die Registrierungsausnahme wurde entfernt. `LayerConcordanceAnalyzer`/TKE019 verbietet Root zusätzlich Referenzen auf Modules, Graphics und Core. `ProjectPurityArchitectureTests.RootUsesCompositionWithoutDirectCoreGraphicsOrModulesReferences` prüft direkte `.csproj`-Referenzen anhand der Assembly-/Projektidentität.

---

## 🛡️ TKE003 — Root gibt keine Modulressourcen frei

**Schutzabsicht**
Freigabe ist Aufgabe des besitzenden Moduls. Die Wurzel koordiniert Phase und Reihenfolge, sie besitzt nichts.

**Erkannte Verletzung**
Root ruft eine erkennbare Cleanup-Methode auf einem modul-owned Typ oder Manager auf. Erkannt werden `Dispose`, `Disposed`, `DisposeRenderResources`, `ReleaseResourceBindings` sowie Namen, die mit `Dispose` oder `Release` beginnen.

**Warum problematisch**
Die Wurzel würde modulinterne Freigabe übernehmen und damit Ownership und Kontextgrenzen verletzen. Freigabe-Reihenfolgen und Thread-Affinität wären nicht mehr durch das Modul erklärt, sondern durch externe Aufrufe bestimmt.

**Beispiel**

```csharp
// Verboten: Root gibt Modul-Ressourcen selbst frei.
modules.Texture.Manager.Dispose();
modules.Graphics.Manager.ReleaseResourceBindings();
```

**Korrekte Vorgehensweise**
Das Modul gibt seine Ressourcen in seiner Freigabe-Phase frei. Die Orchestrierung ruft die Phase in dem vom Modul erklärten Kontext auf:

```text
🧹 Disposed() im Modul → Orchestrierung wählt Platform oder Render, je nach Affinität
```

**Technische Durchsetzung**
`ModuleBoundaryAnalyzer` meldet `TKE003` bei Cleanup-Aufrufen auf modul-owned Empfängern oder Methoden. Ergänzt durch Lifecycle-Tests und die Architekturtest-Prüfung der Wurzel.

---

## 🛡️ TKE004 — Vollständiger Modul-Lifecycle

**Schutzabsicht**
Jedes Modul nimmt an allen Lifecycle-Phasen teil. Phasen sind nicht optional.

**Erkannte Verletzung**
Eine Klasse mit `Module`-Suffix in einem Modul-Namespace implementiert den vollständigen Modulvertrag nicht.

**Warum problematisch**
Ein Modul ohne vollständigen Vertrag kann vom Orchestrator nicht kontrolliert werden. Einzelne Phasen würden stillschweigend übersprungen, und der Abbau wäre unvollständig.

**Beispiel**

```csharp
// Verboten: Einstiegsklasse ohne vollständigen Vertrag.
internal sealed class AudioModule
{
    public string Name => "Audio";
}
```

**Korrekte Vorgehensweise**

```csharp
internal sealed class AudioModule : IModule
{
    public string Name => "Audio";
    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;

    public void Build() { }
    public void Configure() { }
    public void Wire(IModuleContext modules, IServiceContext services) { }
    public void Validate() { }
    public void Activate() { }
    public void Runtime(IRuntimeRegistry registry) { }
    public void Shutdown() { }
    public void Disposed() { }
}
```

**Technische Durchsetzung**
`ModuleBoundaryAnalyzer` prüft Klassen mit `Module`-Suffix in Modul-Namespaces gegen den `IModule`-Vertrag. Meldet `TKE004`. Die Phasenreihenfolge selbst wird zusätzlich durch die Orchestrierung erzwungen und durch Lifecycle-Tests geprüft.

---

# 🧩 Ownership und Vertragsgrenzen

## 🛡️ TKE005 — Facades beenden keine Modul-Lifetime

**Schutzabsicht**
Die spielgerichtete Zugangsseite einer Domäne darf die Lifetime des Moduls nicht beenden. Das Spiel erhält Zugriff, nicht Besitz.

**Erkannte Verletzung**
Eine Facade in einem Facade-Namespace, die einen öffentlichen API-Vertrag implementiert, implementiert `IDisposable` oder `IAsyncDisposable`, ohne ihre exklusiv besessene Ressource zu kennzeichnen.

**Warum problematisch**
Das Spiel würde einen Modulmanager über die Facade freigeben. Damit übernimmt ein externer Consumer modulinterne Freigabe, und die Orchestrierung verliert die Kontrolle über Reihenfolge und Kontext.

**Beispiel**

```csharp
// Verboten: Facade gibt den Gesamtmanager frei.
internal sealed class TextureFacade(ITextureManager manager) : ITexture, IDisposable
{
    public void Dispose() => manager.Dispose();
}
```

**Korrekte Vorgehensweise**
Die Facade bietet Zugriff, das Modul gibt frei:

```csharp
internal sealed class TextureFacade(ITextureManager manager) : ITexture;
```

Eine Facade, die eine einzelne, exklusiv besessene Ressource besitzt, darf freigebbar sein, wenn diese Ressource als engine-owned markiert ist. Der Marker existiert als Attribut; aktuell nutzt ihn kein Modul.

**Technische Durchsetzung**
`ArchitectureBoundaryAnalyzer` prüft Facade-Klassen auf `IDisposable` ohne Owned-Resource-Kennzeichnung. Meldet `TKE005`. Ergänzt durch den Architekturtest `GameFacingFacadesDoNotExposeDisposalOfModuleLifetime`.

---

## 🛡️ TKE006 — Öffentliche API exponiert keine Implementierungstypen

**Schutzabsicht**
Die öffentliche Vertragsschicht definiert Engine-Konzepte. Sie darf keine Implementierungs-, Backend- oder Technologie-Typen nach außen sichtbar machen.

**Erkannte Verletzung**
Ein öffentlich sichtbares Mitglied der Vertragsschicht verwendet in Signatur oder Attributen einen Typ, der nicht zur Vertragsschicht, zur Mathematics-Schicht oder zum Framework gehört. Geprüft werden Parameter, Rückgaben, Properties, Felder, Events, Basistypen, Constraints, generische Argumente und Attribute.

**Warum problematisch**
Ein Spiel würde an Implementierungen gebunden. Ein Backend-Wechsel wäre eine Breaking Change, und die Vertragsschicht würde ihre eigene Abstraktion verlieren.

**Beispiel**

```csharp
// Verboten: ein Backend-Typ in der öffentlichen API.
public Silk.NET.Vulkan.Device Device { get; }

// Verboten: ein Implementierungstyp aus Core oder Modules.
public GraphicsManager Manager { get; }
```

**Korrekte Vorgehensweise**

```csharp
// Erlaubt: Engine-Konzept und Framework-Typen.
public IGraphics Graphics { get; }
public Vec2I<int> ClientExtent { get; }
public bool IsMinimized { get; }
```

**Technische Durchsetzung**
`ArchitectureBoundaryAnalyzer` analysiert öffentlich sichtbare Symbole der API-Assembly und erlaubt nur Typen aus der Vertragsschicht, der Mathematics-Schicht und dem Framework. Meldet `TKE006`. Geprüft durch `PublicApiCannotExposeSilkNetTypesButApiAndMathematicsAreAllowed`.

---

## 🛡️ TKE007 — Modul- und Backend-Verträge nutzen den richtigen Kontext

**Schutzabsicht**
Modul-zu-Modul-Verträge und Backend-Dienste sind getrennte Zugriffskategorien. Modulverträge werden über `IModuleContext` bezogen; Engine- und Backend-Dienste über `IServiceContext`.

**Erkannte Verletzung**

* Ein Modul löst einen Modulvertrag über `IServiceContext` statt `IModuleContext` auf.
* Ein Modul löst einen Engine-/Backend-Vertrag über `IModuleContext` statt `IServiceContext` auf.
* Ein Modul verwendet einen provider-owned Vertrag, ohne als Consumer deklariert zu sein.
* Ein Backend-/Engine-Vertrag trägt keine Provider/Consumer-Policy.

**Warum problematisch**
Ohne Deklaration ist die Abhängigkeitsrichtung nicht erkennbar und nicht prüfbar. Module könnten Verträge beliebiger Domänen auflösen, und die Komposition könnte die falsche Implementierung registrieren – etwa einen Vertrag eines anderen Moduls unter dem Namen eines anderen Moduls.

**Beispiel**

```csharp
// Verboten: ein Modulvertrag wird über den Backend-Service-Kontext aufgelöst.
services.Get<IShaderContract>();

// Verboten: ein Backend-Vertrag wird über den Modulkontext aufgelöst.
modules.GetContract<IGraphicsBackendServices>();
```

**Korrekte Vorgehensweise**

```csharp
[ModuleContractPolicy("Shader", "Material")]
internal interface IShaderContract { /* ... */ }

// Material löst einen Modulvertrag auf; Shader wird separat im ModuleRegistry registriert.
modules.GetContract<IShaderContract>();

// Renderer löst einen Backend-Vertrag auf.
services.Get<IGraphicsBackendServices>();
```

Modulverträge, die mehrere Module implementieren, werden über `IModuleContext.GetContracts<T>()` aggregiert. Die Registry prüft für jeden Provider die Consumer-Policy.

```csharp
foreach (IAssetTypeContributor contributor in modules.GetContracts<IAssetTypeContributor>())
    contributor.RegisterAssetTypes(registry);
```

**Technische Durchsetzung**
Die Policy liegt als `ModuleContractPolicyAttribute` auf dem Contract. `ArchitectureBoundaryAnalyzer` prüft `IServiceContext`-Lookups nur für Engine-/Backend-Contracts, `IModuleContext`-Lookups für provider-owned Modul-Contracts und verbietet Modul-Contracts in `IServiceRegistry`. Meldet `TKE007`. Geprüft durch `ModulesMayResolveOnlyDeclaredServiceConsumers`, `BackendAndModuleContractsUseSeparateContexts` und `CompositionCannotRegisterModuleContractsIntoBackendServiceRegistry`.

> **Metadaten liegen in der internen Schicht**, damit die Composition- und Infrastruktur-Verträge keine Abhängigkeit auf die Modul-Assembly erhalten.

---

## 🛡️ TKE018 — Nur der Eigentümer gibt Ressourcen frei

**Schutzabsicht**
Freigabe gehört zum Provider einer Ressource. Kein anderes Modul darf über einen Vertrag die Freigabe eines fremden Dienstes übernehmen.

**Erkannte Verletzung**
Ein Modul ruft `Dispose`, `DisposeAsync` oder eine `Release`-Methode auf einem Dienst, der über einen Vertrag eines anderen Providers aufgelöst wurde.

**Warum problematisch**
Der Vertrag beschreibt eine Fähigkeit, nicht einen Besitz. Fremde Freigabe zerstört die Ownership-Hierarchie: das besitzende Modul weiß nicht, dass seine Ressource bereits weg ist, und der Abbau läuft in einem falschen Kontext.

**Beispiel**

```csharp
// Verboten: Renderer gibt den Peer-Grafikvertrag frei.
IGraphicsManager graphics = modules.GetContract<IGraphicsManager>();
graphics.Dispose();
```

**Korrekte Vorgehensweise**
Der Renderer nutzt den Vertrag und gibt nur eigene Ressourcen frei:

```csharp
modules.TryGetContract<IGraphicsManager>(out IGraphicsManager? graphics);
// eigene Ressourcen im Disposed() des Renderer-Moduls
```

**Technische Durchsetzung**
`ArchitectureBoundaryAnalyzer` verfolgt innerhalb eines Cleanup-Aufrufs die Dienstauflösung im Ausdruck und prüft den Provider der aufgelösten Vertragsart. Meldet `TKE018`. Geprüft durch `AModuleCannotDisposeAServiceOwnedByAPeerModule`. Zusammenspiel mit TKE003 (Root) und TKE005 (Facades).

> **Grenze der statischen Prüfung:** dynamische Aliase und asynchrone Lifetime sind nicht zuverlässig erkennbar. Diese Fälle werden durch Lifecycle- und Ownership-Tests abgesichert.

---

# 🏃 Laufzeit und Struktur

## 🛡️ TKE008 — Thread-Affinität am Operationspunkt

**Schutzabsicht**
Arbeit läuft in dem Kontext, dem sie gehört: Platform, Game, Render oder Worker.

**Erkannte Verletzung**
Ein Aufruf findet in einem falschen Kontext statt. Die Engine prüft die Rolle am Operationspunkt und wirft eine Affinitätsverletzung.

**Warum problematisch**
Plattform-, Simulations- und GPU-Ressourcen leben in verschiedenen Kontexten. Arbeit im falschen Kontext erzeugt Race Conditions, undefinierte Zustände und Freigaben während laufender Nutzung.

**Beispiel**

```csharp
// Verboten: Darstellung außerhalb des Render-Kontexts.
public void Render()
{
    _threading.RequireRole(ThreadRole.Game);   // falscher Kontext
}
```

**Korrekte Vorgehensweise**

```csharp
public void Render()
{
    _threading.RequireRole(ThreadRole.Render);
}
```

Koordinationsarbeit, die den Eigentümer einer Rolle verlangt, prüft zusätzlich den Eigentümer-Thread.

**Technische Durchsetzung**
Diese Regel ist **nicht statisch durchsetzbar**: dynamische Delegates und Kontext-Übergaben sind per Compiler nicht zuverlässig auflösbar. Die Prüfung erfolgt zur Laufzeit über den Threading-Kontext (`RequireRole`, `RequireRoleOwnerThread`) und wird durch Wrong-Role-Tests abgesichert. Es gibt bewusst keine statische Heuristik ohne verlässliche Kontext-Metadaten.

→ Details: [[Engine Threading]]

---

## 🛡️ TKE010 — Modul-Hintergrundarbeit nutzt den Worker-Contract

**Schutzabsicht**
Hintergrundarbeit läuft über den Engine-Worker-Pool mit Abbruch- und Ergebnis-Übergabe, nicht über selbst erzeugte Threads oder Tasks.

**Erkannte Verletzung**
Modulcode erzeugt eigene Hintergrundausführung: `Task.Run`, `TaskFactory.StartNew`, `ThreadPool.Queue*` oder `new Thread(...)`.

**Warum problematisch**
Selbst erzeugte Arbeit entzieht sich der Engine-Koordination: sie wird beim Shutdown nicht abgebrochen, Ergebnisse landen nicht im Game-Kontext, und die Worker-Rolle wird nicht eingehalten. Ein Modul würde die Laufzeitstruktur umgehen.

**Beispiel**

```csharp
// Verboten: Modul startet eigene Hintergrundarbeit.
Task.Run(() => CompileShader(path));
new Thread(() => ReadConfig(path)).Start();
```

**Korrekte Vorgehensweise**

```csharp
// Erlaubt: Arbeit über den deklarierten Worker-Contract.
workerPool.Submit(token => CompileShader(path, token));
```

Ergebnisse werden im Game-Kontext entgegengenommen.

**Technische Durchsetzung**
`ArchitectureBoundaryAnalyzer` meldet `TKE010` für die verbotenen Scheduling-Formen im Modulbereich. Engine-Core und Test-Doubles sind davon ausgenommen. Geprüft durch `ModuleBackgroundWorkMustUseTheWorkerContract`, `EngineWorkerPoolSubmissionIsAllowedForModuleBackgroundWork` und `DirectThreadPoolAndThreadConstructionAreRejectedInModules`.

→ Details: [[Engine Threading]]

---

## 🧪 TKE012 — Jedes Modul besitzt Manager und Facade

**Schutzabsicht**
Eine Domäne kapselt ihre Logik in einem Manager und stellt ihre Fähigkeit über eine Facade bereit.

**Erkannte Verletzung**
Ein registriertes Modul besitzt keinen echten Manager oder keine im Modul implementierte API-Facade. Leere Markerklassen genügen nicht.

**Warum problematisch**
Ohne Manager fehlt die interne Zuständigkeit der Domäne; ohne Facade wird Modulinternals nach außen sichtbar oder die Domäne hat keinen öffentlichen Zugang für das Spiel.

**Beispiel**

```csharp
// Verboten: Modul ohne eigene Manager-Komponente.
internal sealed class AudioModule : IModule { /* nur Name */ }
```

**Korrekte Vorgehensweise**

```text
📦 AudioModule
   ├── Manager  → interne Domänenlogik und Zustand
   └── Facade   → öffentlicher API-Vertrag der Domäne
```

**Technische Durchsetzung**
Architekturtest über alle zur Kompilierung gefundenen `IModule`-Typen: `EveryModuleOwnsAManagerAndHasAPublicApiFacade`. Keine Compiler-Diagnose.

---

## 🛡️ TKE013 — API-Verträge werden nur durch Facades implementiert

**Schutzabsicht**
Die Implementierung eines öffentlichen API-Vertrags einer Domäne liegt in der Facade-Grenze dieser Domäne.

**Erkannte Verletzung**
Ein Typ in der Modul-Assembly implementiert einen öffentlichen API-Vertrag außerhalb eines Facade-Namespace.

**Warum problematisch**
Manager, Registry oder Domain-Typen würden als öffentliche Zugangsseite dienen. Die öffentliche Seite wäre an interne Strukturen gebunden, und die Facade-Grenze wäre nicht mehr erkennbar.

**Beispiel**

```csharp
// Verboten: Implementierung außerhalb der Facade-Grenze.
internal sealed class ShaderRegistry : IShaderProgramRegistration { /* ... */ }
```

**Korrekte Vorgehensweise**
Adapter mit API-Aufgabe liegen innerhalb der Facade-Grenze der Domäne:

```csharp
namespace TKingEngine.Modules.Material.Facade;

internal sealed class MaterialProgramAdapter : IShaderProgramRegistration { /* ... */ }
```

**Technische Durchsetzung**
`ArchitectureBoundaryAnalyzer` prüft Modul-Typen gegen API-Interfaces und den Facade-Namespace. Meldet `TKE013`. Ergänzt durch den Architekturtest `ApiContractsAreImplementedOnlyByFacadeTypes`.

---

# 🧱 Schicht- und Technologiegrenzen

## 🛡️ TKE014 — Spiele verwenden nur API, Mathematics und den Einstieg

**Schutzabsicht**
Ein Spiel arbeitet mit Engine-Konzepten und dem öffentlichen Einstieg. Es greift nicht in Implementierungsschichten.

**Erkannte Verletzung**

* Spielcode referenziert einen Typ einer Engine-Assembly außer Vertragsschicht, Mathematics und dem Engine-Einstieg.
* Ein Spielprojekt referenziert eine Implementierungs-Assembly als Projektreferenz, auch wenn der Typ nicht verwendet wird.

**Warum problematisch**
Das Spiel würde an Engine-Implementierungen gebunden. Interne Änderungen wären Breaking Changes, und die Trennung zwischen Spiel und Engine aufgehoben.

**Beispiel**

```csharp
// Verboten: Spiel greift in die Laufzeit.
EngineLoop loop = /* ... */;

// Verboten: Projektreferenz auf eine Implementierungsschicht.
<ProjectReference Include="..\TKingEngine.Core\TKingEngine.Core.csproj" />
```

**Korrekte Vorgehensweise**

```csharp
// Erlaubt: öffentlicher Einstieg und öffentliche Verträge.
    EngineIgniter.Ignite(game);
IGraphics graphics = context.Graphics;
```

**Technische Durchsetzung**
`ArchitectureBoundaryAnalyzer` prüft alle Assemblys außerhalb des Engine-Namensraums: Typreferenzen und die vollständige Liste der referenzierten Assemblys am Kompilierungsende. Meldet `TKE014`. Geprüft durch `GamesMayUseTheRootIgniterButNotOtherRootImplementations` und `GameProjectCannotReferenceAnImplementationAssemblyEvenWhenUnused`. Über das NuGet-Paket der Vertragsschicht gilt dieselbe Grenze auch für externe Consumer.

---

## 🛡️ TKE015 — Backend-Technologien bleiben in der Infrastruktur

**Schutzabsicht**
Technologie-Typen sind Implementierungsdetail der Infrastruktur. Engine-Konzepte bleiben technologie-neutral.

**Erkannte Verletzung**
Ein Typ aus einem Technologie-Namespace wird außerhalb der Infrastruktur referenziert. Erkannt werden Technologie-Namespaces, Integrations-Namespaces und Typen aus Assemblys, die weder Engine- noch Framework-Assemblys sind.

**Warum problematisch**
Die Engine-Architektur würde von einer konkreten Technologie bestimmt. Ein Backend-Wechsel würde Schichten und öffentliche Verträge erreichen, und die Abstraktion hörte auf, eine Abstraktion zu sein.

**Beispiel**

```csharp
// Verboten: Technologie-Typ in der Grafikschicht.
using Silk.NET.Vulkan;

// Verboten: Integrations-Typ in der Kompositionswurzel.
var settings = new VulkanSettings();
```

**Korrekte Vorgehensweise**
Die Wurzel transportiert Auswahl-Informationen, keine konkreten Technologie-Settings. Die Infrastruktur löst das Backend über ihren Service-Vertrag auf:

```text
🚀 Root → Provider-Auswahl → ⚙️ Infrastructure Backend-Resolver → 🌋 konkrete Integration
```

**Technische Durchsetzung**
`ArchitectureBoundaryAnalyzer` prüft Typreferenzen in Vertragsschicht, Composition, Core, Graphics, Modulen, Root und Spielcode. Meldet `TKE015`. Ergänzt durch Architekturtests: Technologie-Pakete nur in Infrastruktur und Tests, Integrations-Namespaces nur in Infrastruktur, und die Projektgrenze zwischen Grafikschicht und Infrastruktur.

---

## 🧪 TKE016 — Integrationen folgen dem gemeinsamen Muster

**Schutzabsicht**
Technische Pakete werden nach einem einheitlichen Weg integriert, nicht durch zusätzlich erfundene Plugin- oder Resolver-Systeme.

**Erkannte Verletzung**
Ein Integrationspfad weicht vom Muster ab: fehlender neutraler Service-Vertrag, fehlende Factory, Integration außerhalb der Infrastruktur oder ein zweites Auswahl-System neben dem bestehenden Muster.

**Warum problematisch**
Uneinheitliche Integrationswege machen Backend-Auswahl unnachvollziehbar und erzeugen parallele Mechanismen für dasselbe Problem.

**Beispiel**

```text
Verboten: ein Modul referenziert ein Technologie-Paket direkt.
Verboten: ein neues Plugin-System neben dem bestehenden Resolver-Muster.
```

**Korrekte Vorgehensweise**

```text
🤝 neutraler engine-interner Service-Contract
   ↓
⚙️ Infrastructure-Factory (CreateResolver / CreateService)
   ↓
🧩 Kontext und Resolver
   ↓
🌋 konkrete Integration unter Infrastructure/<Domäne>/Integration/<Provider>
```

Bei einem festen Einzelprovider genügt der Factory-Handoff ohne Resolver. Ein Resolver wird erst bei mehreren tatsächlich unterstützten Providern ergänzt.

**Technische Durchsetzung**
Architekturtest über Paketreferenzen, Namespace-Grenzen und Contract-Struktur plus Code-Review anhand dieses Musters. Keine Compiler-Diagnose.

---

## 🧪 TKE017 — Vertragsschicht und Infrastruktur hängen nicht von Core ab

**Schutzabsicht**
Die unteren Schichten dürfen nicht von der Laufzeit abhängen. Die Abhängigkeitsrichtung ist eindeutig.

**Erkannte Verletzung**
Die Vertragsschicht oder die Infrastruktur hängt direkt oder transitiv von der Core-Assembly ab.

**Warum problematisch**
Eine untere Schicht würde Laufzeitkonzepte enthalten. Damit wäre die Schichtordnung verletzt, und Core könnte nicht ohne Rückwirkung geändert werden.

**Beispiel**

```xml
<!-- Verboten -->
<ProjectReference Include="..\TKingEngine.Core\TKingEngine.Core.csproj" />
```

**Korrekte Vorgehensweise**
Die Schichtordnung bleibt erhalten: höhere Schichten verwenden niedrigere, nie umgekehrt.

**Technische Durchsetzung**
Architekturtest über die transitive Abschlussmenge der Projektreferenzen: `ApiAndInfrastructureCannotDependOnCoreEvenTransitively`. Zusätzlich prüft ein Test, dass die Grafikschicht nicht transitiv von der Infrastruktur abhängt. Keine Compiler-Diagnose.

---

## 🧪 TKE011 — Sichtbarkeits-Freigaben folgen einer Allowlist

**Schutzabsicht**
Interne Sichtbarkeit wird gezielt freigegeben, nicht beliebig.

**Erkannte Verletzung**
Eine Sichtbarkeits-Freigabe auf eine unbekannte, doppelte oder nicht geprüfte Assembly.

**Warum problematisch**
Unkontrollierte interne Sichtbarkeit macht Schichtgrenzen durchlässig: Typen einer Schicht wären trotz Grenzziehung erreichbar.

**Beispiel**

```csharp
// Verboten: Freigabe auf eine nicht in der Allowlist stehende Assembly.
[assembly: InternalsVisibleTo("TKingEngine.SomeTool")]
```

**Korrekte Vorgehensweise**
Freigaben nur für die geprüften Assemblys, die den Zugriff tatsächlich benötigen.

**Technische Durchsetzung**
Architekturtest `InternalsVisibleToEntriesMatchTheReviewedAssemblyAllowlist`. Keine Compiler-Diagnose.

---

# 🔀 Schichtkonkordanz

## 🛡️ TKE019 — Schicht-Abhängigkeitsrichtung folgt dem Schichtensystem

**Schutzabsicht**
Die Abhängigkeitsrichtung zwischen Engine-Assemblys ist im Schichtensystem definiert. Höhere Schichten verbrauchen niedrigere, niemals umgekehrt. Der Kern (`Core`) und die Vertragsschichten sind gegen Einschleusung fremder Verantwortlichkeiten geschützt.

**Erkannte Verletzung**
Ein Typ einer für die kompilierte Assembly verbotenen Engine-Assembly wird referenziert – als Typ, Cast, `is`, Objektcreation oder Attribut. Die Prüfung vergleicht die **besitzende Assembly** des referenzierten Typs, niemals Namespace-Strings. Verbotene Mengen pro Assembly:

| Kompilierte Assembly | Verbotene referenzierte Assemblys |
|---|---|
| `Mathematics` | alle Engine-Assemblys |
| `API` | Internal, Composition, Core, Graphics, Infrastructure, Modules, Root, Assets |
| `Internal` | Composition, Core, Graphics, Infrastructure, Modules, Root, Assets |
| `Graphics` | Composition, Core, Infrastructure, Modules, Root, Assets |
| `Composition` | Root, Assets |
| `Infrastructure` | Composition, Core, Modules, Root, Assets |
| `Core` | Composition, Graphics, Infrastructure, Modules, Root, Assets |
| `Modules` | Composition, Root, Assets |
| `Root` | Core, Graphics, Modules |

**Warum problematisch**
Ohne erzwungene Richtung werden untere Schichten von Laufzeit- oder Domänenwissen durchseucht: Core würde zum Sammelbecken, die Vertragssicht verlöre ihre Portabilität, und Backend-Wechsel erreichten Schichten, die nichts von Backends wissen dürfen.

**Beispiel**

```csharp
// Verboten: Core referenziert einen Modul-Typ.
namespace TKingEngine.Core.Loop;
internal sealed class EngineLoop
{
    internal void Use(TKingEngine.Modules.Window.WindowManager manager) { }
}
```

**Korrekte Vorgehensweise**
`Composition` ist die obere Modul-Integrationsschicht und darf `Core`, `Graphics`, `Infrastructure` und `Modules` zusammenführen. `Modules` und `Core` hängen nicht zurück von `Composition`. Root verwendet Composition als einzige Modul-Integrationsgrenze und darf weder Core-, Graphics- noch Modules-Typen referenzieren.

**Technische Durchsetzung**
`LayerConcordanceAnalyzer` prüft in jeder eingebundenen Engine-Assembly die besitzende Assembly jedes referenzierten Typs gegen die Matrix. Meldet `TKE019` mit Severity `Error`. Ergänzend prüft `DirectProjectReferencesFollowTheEngineLayerGraph` die Projektdateien; `RootUsesCompositionWithoutDirectCoreGraphicsOrModulesReferences` hält die Root-Grenze explizit fest. Typreferenztests umfassen Core→Modules, Modules→Root, Composition→Modules/Core und Root→Modules/Core/Graphics.

> **Grenze der statischen Prüfung:** Es werden nur Typreferenzen geprüft, keine Assembly-Referenzlisten. MSBuild übt alle transitiven Projektreferenzen an den Compiler durch – ein Compile-Ende-Check würde Fehlalarme erzeugen (Core erhält Graphics transitiv über Composition, ohne einen Typ zu verwenden). Die Richtung **direkter** Projektreferenzen wird stattdessen durch den Architekturtest `DirectProjectReferencesFollowTheEngineLayerGraph` auf Build-Ebene erzwungen.

---

## 🛡️ TKE020 — Namespaces gehören zur besitzenden Assembly

**Schutzabsicht**
Namespace-Zuordnung ist die Grundlage mehrerer Analyzer-Entscheidungen (Moduldomänen, Provider-Identität). Ein Typ, der in einer fremden Assembly unter einem fremden Namespace deklariert wird, täuscht diese Prüfungen und verschleiert die Schichtzugehörigkeit.

**Erkannte Verletzung**
Ein Typ in einer Engine-Assembly deklariert einen Namespace, der nicht mit dem Namen dieser Assembly beginnt – außerhalb der dokumentierten, begründeten Brückenliste (`ApprovedNamespaceBridges`).

**Warum problematisch**
Namespace-basierteownership wird spoofbar: ein Backend-Vertrag im `Internal`-Namespace innerhalb der Infrastructure-Assembly entzieht sich Backend- und Schichtprüfungen. Die Drift ist genau die Stelle, an der spätere Refactorings blind zuschlagen.

**Beispiel**

```csharp
// Verboten: Typ der Infrastructure-Assembly im Internal-Namespace.
// TKingEngine.Infrastructure/Input/Backend/IInputBackend.cs
namespace TKingEngine.Internal.Input.Backend;
internal interface IInputBackend { /* ... */ }
```

**Korrekte Vorgehensweise**
Der Typ gehört namespace-seitig in seine Assembly (`TKingEngine.Infrastructure.Input.Backend`), oder die Schichtzugehörigkeit wird architektonisch neu entschieden. Bestehende Abweichungen sind als **bekannte Drift mit Ratchet** hinterlegt (siehe unten) und müssen aufgelöst werden; neue Abweichungen sind verboten.

**Bekannte Drift (Ratchet):**
* ✅ Aufgelöst (Phase 2): `TKingEngine.Infrastructure` → `TKingEngine.Internal.Input.Backend` (`IInputBackend`) — Namespace auf `TKingEngine.Infrastructure.Input.Backend` korrigiert.
* ✅ Aufgelöst (Phase 2): `TKingEngine.Internal` → `TKingEngine.Core.Time.Timing` (Zeitverträge `ITime`, `IFrameTime`, `IFixedTime`, `ITimeUpdater`) — Namespace auf `TKingEngine.Internal.Core.Time.Timing` korrigiert.
* ✅ Aufgelöst (Phase 2, Owner-Entscheidung: Umbenennen am Ort): `TKingEngine.Modules` → `TKingEngine.Composition.Modules.Contracts.Configuration` (`ConfigurationRoots`, `ConfigurationRootResolver`) — Namespace auf `TKingEngine.Modules.Configuration` korrigiert.

**Begründete Brücke (bleibt):**
* `TKingEngine.Modules` → `TKingEngine.UI` (etabliertes UI-Modul-Wurzelnamespace)

**Technische Durchsetzung**
`LayerConcordanceAnalyzer` prüft jede deklarierte Typ-Klasse gegen den Assembly-Besitz und die Brückenliste. Der Prüfbereich umfasst **jede** Engine-Assembly (nicht nur die mit TKE019-Eintrag) – Keeper, Assets und künftige Assemblys eingeschlossen. Meldet `TKE020` mit Severity `Error`. Geprüft durch `ForeignNamespaceInsideInfrastructureIsAnError`, `ForeignNamespaceInAnyEngineAssemblyIsAnError`, `OwnNamespaceIsAllowed` und `ApprovedBridgeNamespaceIsTolerated`.

---

## 🧪 TKE021 — Dokumentationsprojekt enthält keinen Quellcode

**Schutzabsicht**
`TKingEngine.Documentation` ist ein reines Markdown-Projekt.

**Erkannte Verletzung**
Handgeschriebene `.cs`-Dateien (außerhalb von `bin`/`obj`) oder `Compile`-Einträge im Dokumentationsprojekt.

**Technische Durchsetzung**
Architekturtest `DocumentationProjectContainsNoHandWrittenSourceCode`. Keine Compiler-Diagnose, da das Projekt nicht kompiliert wird.

---

## 🧪 TKE022 — Keeper trägt keine Engine-Abhängigkeit

**Schutzabsicht**
Der Keeper ist Build-Werkzeug; die Engine-Runtime kennt ihn nicht.

**Erkannte Verletzung**
Der Keeper referenziert eine Engine-Assembly als Projektreferenz oder trägt ein Paket aus einer fremden Familie (ausgenommen die Roslyn-Compilerplattform).

**Technische Durchsetzung**
Architekturtest `KeeperProjectIsABuildToolWithoutEngineDependencies` prüft Projektreferenzen und Paketreferenzen.

---

## 🧪 TKE023 — Mathematics ist abhängigheitsfrei

**Schutzabsicht**
Mathematics ist die isolierte Basisschicht für Engine und Anwendung.

**Erkannte Verletzung**
Das Mathematics-Projekt besitzt eine Projektreferenz oder ein Paket.

**Technische Durchsetzung**
Architekturtest `MathematicsHasNoEngineDependenciesAtAll` prüft Projektreferenzen und Paketreferenzen; zusätzlich verhindert `TKE019` Mathematics-Referenzen auf jede Engine-Assembly im Quelltext.

---

## 🛡️ TKE024 — Jedes Modul besitzt einen Contracts-Ordner

**Schutzabsicht**
Jedes Modul hat einen festen Ort für seine eigenen Verträge. Diese Struktur hängt nicht davon ab, ob das Modul heute schon Peer-Serviceverträge benötigt.

**Erkannte Verletzung**
Eine Modulklasse im Projekt `TKingEngine.Modules` besitzt unter ihrem Modulverzeichnis keine `Contracts`-C#-Quelldatei.

**Warum problematisch**
Ohne festen Vertragsort werden spätere Modulgrenzen uneinheitlich; Entwickler legen neue Verträge dann leicht in zentralen Sammelbereichen oder im Implementierungsordner ab. Ein heute abhängigkeitfreies Modul soll nicht erst beim ersten Peer-Vertrag strukturell umgebaut werden müssen.

**Beispiel**

```text
Modules/Audio/AudioModule.cs
```

führt zu `TKE024`, wenn `Modules/Audio/Contracts/` keine C#-Quelldatei enthält.

**Korrekte Vorgehensweise**

```text
Modules/Audio/AudioModule.cs
Modules/Audio/Contracts/Contracts.cs
```

Der Ordner darf zunächst nur einen Namespace-Platzhalter enthalten:

```csharp
namespace TKingEngine.Modules.Audio.Contracts;
```

**Technische Durchsetzung**
`ModuleBoundaryAnalyzer` (`TKE024`, Fehler) prüft beim Build der Modules-Assembly, ob für jedes Modul eine Quelldatei unter dessen `Contracts`-Pfad kompiliert wird. Positive und negative Analyzer-Tests stehen in `ModuleBoundaryAnalyzerTests`.

---

## 🛡️ TKE050 — Pro Quelle genau ein Top-Level-Typ

**Schutzabsicht**
Die Unique-Class-Regel: Jede Klasse besitzt eine eigenständige, klar definierte Verantwortung und ist damit einzigartig navigierbar. Die Quelldatei ist die Einheit dieser Verantwortung — Datei = Typ = Verantwortung. Verschachtelte Typen sind bereits durch TKE049 geregelt; TKE050 schließt die Lücke bei Top-Level-Typen.

**Erkannte Verletzung**
Eine C#-Quelle deklariert mehr als einen Top-Level-Typ (Klasse, Struct, Interface, Enum, Record oder Record-Struct) — direkt in der Compilation-Unit oder in einem Namespace-Block.

**Warum problematisch**
Sammel-Dateien verstecken Verantwortungsansammlungen: Ein Typ kann scheinbar sauber wirken, während die Datei mehrere eigenständige Aufgaben trägt (historischer Fall `TKE.Neutral/Graphics/Shader`: 14 Typen in einer Datei). Solange die Regel nicht maschinell geprüft wird, existiert sie nur als Konvention und driftet wieder ein — genau das war die Ursache der nicht gesplitteten Shader-Klassen trotz bestehenden Architekturregeln.

**Beispiel**

```csharp
// Verboten: zwei Top-Level-Typen in einer Datei.
// TKingEngine.Modules/Renderer/Queue/RenderQueue.cs
internal sealed class RenderQueue
{
    // ...
}

internal readonly record struct RenderObject(/* ... */);
```

**Korrekte Vorgehensweise**
Jeder Top-Level-Typ erhält eine eigene Datei; Dateiname = Typname, Namespace = Ordnerstruktur. Der zweite Typ zieht in eigene Datei um (`RenderObject.cs` im selben Ordner und Namespace). Enums, Records und Record-Structs zählen uneingeschränkt mit.

**Technische Durchsetzung**
`CodeArchitectureAnalyzer` (`TKE050`) meldet jeden zusätzlichen Top-Level-Typ einer Quelle. Severity ist `Warning` wie in der gesamten CodeArchitecture-Familie (TKE030–TKE049): Die Korrektur ist ein manueller, struktureller Schnitt ohne sicheren Automatismus — ein CodeFix ist bewusst nicht möglich, analog zu TKE049. Der Prüfbereich umfasst jede eingebundene Engine-Assembly (Datei- und Block-Namespaces). Geprüft durch `MultipleTopLevelTypesInOneFileAreFlagged`, `ExtraTypesInsideNamespaceBlocksAreFlagged` und `SingleTopLevelTypePerFileIsAccepted` in `CodeArchitectureAnalyzerTests`.

**Bekannte Drift (Ratchet):** ✅ Aufgelöst (2026-12-30): alle Bestand-Verletzungen wurden bereinigt — `TKingEngine.Neutral/Graphics/Shader` (27 Dateien, 1 Typ pro Datei), `GraphicsVertexLayout.cs`, `IRuntimeSettings.cs`, `IAssets.cs`, `IAssetLoader.cs`, `IWindowPlatform.cs`, `ConfigurationValue.cs`, `ConsoleLogger.cs`, `RenderQueue.cs`, `ShaderHotReloadCoordinator.cs`. Solution-weit ist die Regel damit aktuell verletztungsfrei.

---

# 🧊 Zurückgestellt

## ⚠️ TKE009 — Anforderungen bestimmen die Modulkomposition

**Status: zurückgestellt.** Es existiert keine Durchsetzung und kein verbindliches Verhalten.

Die Komposition verwendet derzeit die explizite, feste Registrierungsreihenfolge. Eine automatische Komposition aus Anforderungen ist **bewusst nicht implementiert**, bis die Architekturentscheidung ausdrücklich getroffen wird.

> **Regel für Änderungen:** bis diese Entscheidung vorliegt, werden Modulregistrierung, Anforderungen und Auflösungsmechanismus nicht verändert.

---

# 🧭 Regel ergänzen

Eine neue Keeper-Regel wird nur in diesem Dokument ergänzt. Die allgemeine Architekturübersicht bleibt unverändert.

Jede Regel folgt demselben Schema:

| Feld | Inhalt |
|---|---|
| **Fehlernummer** | stabile `TKE`-ID, lückenlos vergeben und nie wiederverwendet |
| **Regelname** | kurze, eindeutige Bezeichnung |
| **Schutzabsicht** | welche Architekturregel geschützt wird |
| **Erkannte Verletzung** | welches konkrete Fehlverhalten erkannt wird |
| **Warum problematisch** | welches architektonische Risiko entsteht |
| **Beispiel** | verständliches Beispiel aus dem Repository |
| **Korrekte Vorgehensweise** | wie die Architektur stattdessen verwendet wird |
| **Technische Durchsetzung** | Mechanismus, Prüfbereich und Test |

### 📋 Pflichteinträge für eine neue Regel

* eine stabile ID und ein eindeutiger Name
* mindestens ein negativer und ein positiver Test
* eng definierte Ausnahmen, ausdrücklich begründet
* der Durchsetzungsmechanismus: Analyzer, Architekturtest oder Runtime-Prüfung
* bei Analyzer: Severity `Error`, außer statische Informationen reichen zur Runtime-Prüfung nicht aus
* Eintrag im Regelregister mit Status

### 🚫 Nicht als Regel dokumentieren

* Regeln, die nur geplant sind → als zurückgestellt kennzeichnen
* Architekturprinzipien ohne technische Durchsetzung → in der Architekturübersicht, nicht hier
* Regeln, deren Funktion nicht eindeutig aus dem Code ermittelt werden kann → entsprechend kennzeichnen statt Funktion zu unterstellen

---

# 📚 Relevant Code References

### 🛡️ Analyzer

```text
TKingEngine.Keeper/ModuleBoundaryAnalyzer.cs
TKingEngine.Keeper/ArchitectureBoundaryAnalyzer.cs
TKingEngine.Keeper/LayerConcordanceAnalyzer.cs
TKingEngine.Keeper/CodeArchitectureAnalyzer.cs
TKingEngine.Keeper/TKingEngine.Keeper.csproj
```

### 🔌 Einbindung

```text
TKingEngine.API.csproj
TKingEngine.Internal.csproj
TKingEngine.Composition.csproj
TKingEngine.Core.csproj
TKingEngine.Neutral.csproj
TKingEngine.Infrastructure.csproj
TKingEngine.Modules.csproj
TKingEngine.Root.csproj
```

### 🧾 Contract-Metadaten

```text
TKingEngine.Internal/Composition/ModuleArchitectureAttributes.cs
TKingEngine.Core/Module/IModule.cs
TKingEngine.Core/Module/Lifecycle/*Module.cs
TKingEngine.Core/Services/IService*.cs
TKingEngine.Modules/<Module>/Contracts/*Contracts.cs
TKingEngine.Internal/Assets/IAssetLoader.cs
TKingEngine.Internal/Shader/Binary/IShaderBinarySource.cs
```

### 🧪 Prüfungen

```text
TKingEngine.Tests/Architecture/ModuleBoundaryAnalyzerTests.cs
TKingEngine.Tests/Architecture/ArchitectureBoundaryAnalyzerTests.cs
TKingEngine.Tests/Architecture/LayerConcordanceAnalyzerTests.cs
TKingEngine.Tests/Architecture/CodeArchitectureAnalyzerTests.cs
TKingEngine.Tests/Architecture/KeeperArchitectureTests.cs
TKingEngine.Tests/Architecture/ProjectPurityArchitectureTests.cs
TKingEngine.Tests/Architecture/ModuleBoundaryArchitectureTests.cs
TKingEngine.Tests/Architecture/EngineOrchestratorLifecycleTests.cs
```

---

# 🧭 Bedeutung für Menschen und KI

Der Keeper macht Architekturgrenzen **vor der Laufzeit** sichtbar. Eine Implementierung, die kompiliert und läuft, kann trotzdem architektonisch falsch sein – der Keeper unterscheidet diese Fälle.

Für eine KI ist dieses Dokument die verbindliche Antwort auf die Frage: **welche Grenzen dürfen ohne bewusste Architekturentscheidung nicht verletzt werden.**

> **Der Keeper bewacht die Architektur beim Build. Die Engine-Runtime kennt ihn nicht.**

---
