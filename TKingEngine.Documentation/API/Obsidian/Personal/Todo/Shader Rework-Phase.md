Ich zerlege deine Foundation jetzt in **aufeinander aufbauende Implementierungsphasen**, die du einzeln an OpenCode geben kannst, jeweils zusammen mit der vollständigen Foundation.

Dabei ist das Ziel nicht, künstlich möglichst viele Phasen zu erzeugen. Jede Phase soll einen klaren architektonischen oder technischen Abschluss haben, damit OpenCode nicht gleichzeitig fünf miteinander verknüpfte Systeme umbaut.

**Regel für jede Phase:** OpenCode implementiert ausschließlich den Scope der aktuellen Phase, prüft die Auswirkungen auf bestehende Architektur, dokumentiert die Änderungen und meldet offene Entscheidungen. Du prüfst die Umsetzung, bevor wir die nächste Phase freigeben.

# **SHADER REWORK – Implementation Roadmap**

## **~~Phase 0 – Architectural Baseline & Rework Preparation~~**

Ziel: Das bestehende Repository als Ausgangspunkt für den Rework festlegen, bevor strukturelle Veränderungen vorgenommen werden.

**Umsetzung:**

- Bestehende Shader-bezogene Projekte, Klassen und Abhängigkeiten anhand des aktuellen Repository-Standes verifizieren.
- Bestehende Shader-Implementierungen und Übergangslösungen identifizieren.
- Bereits vorhandene Funktionalitäten und deren tatsächliche Verwendung dokumentieren.
- Abhängigkeiten zwischen Assets, Shader Module, Compiler, Graphics und Graphics Integration erfassen.
- Bestehende Architekturprobleme und notwendige Migrationen identifizieren.
- Die Foundation mit dem realen Ist-Zustand abgleichen.

**Ergebnis:**

Ein verifizierter Ausgangspunkt für die Umsetzung. Keine unnötigen Neuentwicklungen oder Änderungen, bevor die tatsächlichen Abhängigkeiten verstanden sind.

## **~~Phase 1 – Shader Ownership & Structural Separation~~**

Ziel: Die Verantwortlichkeiten der Shader-System-Komponenten sauber etablieren und bestehende Fehlzuordnungen beseitigen.

**Umsetzung:**

- Shader-spezifische Verantwortlichkeiten aus fremden Modulen herauslösen, sofern sie dort architektonisch falsch liegen.
- Shader-spezifische Hot-Reload-Verantwortlichkeiten aus TKE.Assets entfernen und dem Shader Module zuordnen.
- Direkte Abhängigkeiten auf konkrete Compilerimplementierungen im Shader Module beseitigen.
- Shader-Verantwortlichkeiten innerhalb der vorhandenen Projektstruktur entsprechend der Foundation ordnen.
- Root und Composition auf reine Wiring-Verantwortlichkeiten begrenzen.
- Bestehende Übergangsarchitektur identifizieren und gezielt ablösen.
- Unnötige Projektneugründungen vermeiden.

**Ergebnis:**

**Klare Ownership und saubere strukturelle Grenzen.**

Das Shader System ist strukturell von Asset System, Compiler-Wrapper, Graphics und Renderer getrennt, ohne bereits sämtliche Shader-Funktionalitäten neu zu implementieren.

## **~~Phase 2 – Shader Domain & Core Contracts~~**

Ziel: Das logische Fundament des Shader Systems etablieren.

**Umsetzung:**

- Shader-Domain-Konzepte und grundlegende Verträge definieren.
- Shader Source Asset, Source Unit, Compilation Request, Artifact, Program, Variant und Pipeline als getrennte Konzepte etablieren.
- Shader-Identitäten und erforderliche Metadaten definieren.
- Verantwortlichkeiten und Abhängigkeiten der Domain-Verträge festlegen.
- Compiler-agnostische Shader-Verträge etablieren.
- API- und Domain-Verträge von konkreten Compiler- und Graphics-API-Implementierungen isolieren.
- Bestehende Shader-Verträge auf die neue Domain-Struktur migrieren.

**Ergebnis:**

**Eine klare Shader Domain als Grundlage aller folgenden Implementierungen.**

## **~~Phase 3 – Compiler Integration & Capability Model~~**

Ziel: Compiler-Technologien austauschbar und über definierte Verträge nutzbar machen.

**Umsetzung:**

- Compiler-Integrationsverträge etablieren.
- Compiler-Capabilities explizit definieren.
- Compiler-Identität und Versionsinformationen abbilden.
- Compiler-Ausgabeformate und unterstützte Shader-Sprachen repräsentieren.
- Unterstützte Shader-Stages, Entry Points, Targets und relevante Optionen abbilden.
- Compiler-Wrapper in TKE.Infrastructure.ShaderCompiler entsprechend der Contracts integrieren.
- Bestehende Shaderc-Integration entsprechend migrieren.
- Compiler-spezifische Ressourcen, Optionsübersetzung und Diagnostik innerhalb der Wrapper kapseln.
- Compiler-Integration für weitere Technologien vorbereiten, ohne DXC bereits vollständig implementieren zu müssen.

**Ergebnis:**

**Ein austauschbares Compiler-Integrationsmodell.**

Die Shader Domain kann Compiler über definierte Verträge nutzen, ohne an Shaderc oder eine konkrete Technologie gebunden zu sein.

## **~~Phase 4 – Shader Source Processing & Dependency Model~~**

Ziel: Shader-Quellen kontrolliert aufbereiten und deren Abhängigkeiten nachvollziehbar machen.

**Umsetzung:**

- Shader Source Units etablieren.
- Shader-Source-Aufbereitung und Processing innerhalb des Shader Systems koordinieren.
- Source Language und Source Identity berücksichtigen.
- Include- und Import-Verarbeitung integrieren.
- Transitive Shader-Abhängigkeiten erfassen.
- Abhängigkeiten zwischen Shader-Quellen und verwendeten Source Units nachvollziehbar machen.
- Asset-System-Integration für Engine-, Game- und weitere Asset-Quellen etablieren.
- Source-Processing-Ergebnisse und ihre relevanten Metadaten verwalten.
- Source Processing von Compiler-Technologie und GPU-Ressourcen trennen.

**Ergebnis:**

**Ein nachvollziehbares Shader-Source- und Dependency-System.**

Shader-Quellen können aufbereitet und ihre Abhängigkeiten ermittelt werden, ohne dass Compiler oder Graphics Integration die Asset-Auflösung übernehmen.

## **~~Phase 5 – Compilation Request & Compilation Workflow~~**

Ziel: Die eigentliche Compilation-Orchestrierung innerhalb des Shader Modules etablieren.

**Umsetzung:**

- Compilation Requests vollständig abbilden.
- Compilation Request Validation etablieren.
- Compiler Resolution und Selection im Shader Module implementieren.
- Compiler-Capabilities gegen konkrete Requests prüfen.
- Compiler-Optionen und Konfiguration kontrolliert übergeben.
- Compiler Execution über die Compiler-Integration koordinieren.
- Cancellation unterstützen.
- Compilation Diagnostics strukturiert zurückgeben.
- Unsupported Requests explizit behandeln.
- Compilation Results und Status nachvollziehbar verwalten.
- Compiler-Wrapper ausschließlich über definierte Verträge verwenden.

**Ergebnis:**

**Ein compiler-unabhängiger Compilation Workflow.**

Das Shader Module entscheidet und orchestriert. Die Infrastructure führt die technologieabhängige Compiler-Integration aus.

## **~~Phase 6 – Artifact Identity, Registry & Management~~**

Ziel: Kompilierte Shader-Ergebnisse zuverlässig identifizieren, verwalten und wiederverwenden können.

**Umsetzung:**

- Compiled Shader Artifacts als immutable Ergebnisse etablieren.
- Artifact Identity implementieren.
- Identitätsrelevante Compilation-Inputs berücksichtigen.
- Artifact Registry etablieren.
- Mehrere Artifacts desselben Shader-Stages, Sources und Entry Points korrekt verwalten.
- Artifacts von Source Assets und Logical Programs trennen.
- Artifact Metadata und Compiler-Informationen verwalten.
- Registry Updates und Artifact Publication kontrolliert implementieren.
- Vorhandene Path- und Stage-basierte Registrierungen migrieren, sofern diese dem Zielmodell widersprechen.

**Ergebnis:**

**Ein zuverlässiges Artifact-Management-System.**

Kompilierte Ergebnisse sind eindeutig identifizierbar und nicht mehr lediglich über Dateipfad und Shader Stage zuzuordnen.

## **~~Phase 7 – Shader Program Architecture~~**

Ziel: Logical Shader Programs als eigenständige Konzepte etablieren und Graphics und Compute gleichberechtigt unterstützen.

**Umsetzung:**

- Shader Programs als eigenständige logische Entitäten implementieren.
- Graphics Programs etablieren.
- Compute Programs etablieren.
- Gemeinsame Program-Grundlagen nutzen, sofern architektonisch sinnvoll.
- Graphics-spezifische Anforderungen von Compute-spezifischen Anforderungen trennen.
- Shader-Stages und Entry Points innerhalb der Program-Modelle abbilden.
- Program Composition und Artifact-Zuordnung etablieren.
- Program Identity und Program State definieren.
- Mehrere Entry Points und geeignete Stage-Konfigurationen berücksichtigen.
- Vorhandene Vertex/Fragment-only Program-Modelle ablösen.
- Program Validation Grundlagen etablieren.

**Ergebnis:**

**Ein eigenständiges Graphics- und Compute-Program-Modell.**

Compute ist kein Sonderfall einer Graphics Pipeline und Graphics Programs sind nicht mehr dauerhaft auf Vertex und Fragment beschränkt.

## **~~Phase 8 – Shader Variants~~**

Ziel: Unterschiedliche Shader- und Program-Konfigurationen kontrolliert verwalten.

**Umsetzung:**

- Shader Variant Model etablieren.
- Variant Identity definieren.
- Defines und relevante Konfigurationen abbilden.
- Varianten mit Compilation Requests und Artifacts verbinden.
- Program Variants berücksichtigen.
- Variant Validation etablieren.
- Variant Configuration und Variant Lifecycle kontrolliert verwalten.
- Identitätsrelevante Variant Inputs berücksichtigen.
- Unkontrollierte Variant-Erzeugung und unnötige Variant-Duplikation vermeiden.

**Ergebnis:**

**Ein kontrolliertes Shader Variant System.**

Varianten werden als definierte Shader-Konfigurationen behandelt und nicht als zufällige Compiler-Optionen oder Dateinamen-Konventionen.

## **~~Phase 9 – Reflection & Logical Interface Validation~~**

Ziel: Shader-Interfaces erkennen, beschreiben und logisch validieren.

**Umsetzung:**

- Reflection Model etablieren.
- Reflection Results verwalten.
- Entry Points und Stage-Informationen erfassen.
- Resource Bindings und relevante GPU-Ressourcenanforderungen erfassen.
- Shader-Interfaces und relevante Schnittstelleninformationen abbilden.
- Resource Requirements und Layout-Informationen beschreiben.
- Specialization Constants berücksichtigen.
- Graphics Program Interface Validation etablieren.
- Compute Program Interface Validation etablieren.
- Logical Reflection von API-spezifischen Native Layouts trennen.
- Reflection und Validation an die Compiler- und Program-Architektur integrieren.

**Ergebnis:**

**Ein compiler- und backend-neutraler Reflection- und Validierungsgrundlagen.**

Shader-Interfaces können analysiert und logical validiert werden, ohne native GPU-Layouts zum Eigentümer des Reflection-Modells zu machen.

## **~~Phase 10 – TKE.Graphics Shader & Pipeline Contracts~~**

Ziel: Die backend-neutralen GPU-Verträge für Shader Modules, Graphics Programs und Compute Programs etablieren.

**Umsetzung:**

- Backend-neutrale GPU Shader Module Contracts etablieren.
- Resource Binding Concepts etablieren.
- Resource Layout Contracts etablieren.
- Pipeline Layout Contracts etablieren.
- Graphics Pipeline Descriptions etablieren.
- Compute Pipeline Descriptions etablieren.
- Graphics- und Compute-spezifische Pipeline-Anforderungen voneinander trennen.
- Shader-related GPU Contracts in TKE.Graphics integrieren.
- Backend-neutrale Pipeline-Konfigurationen etablieren.
- Shader System Concepts von Native GPU Objects trennen.
- SPIR-V nicht als universelle Graphics-Abstraktion voraussetzen.
- Graphics Contracts mit Logical Programs und Reflection-Informationen verbinden.

**Ergebnis:**

**Eine backend-neutrale Shader- und Pipeline-Grundlage innerhalb von TKE.Graphics.**

TKE.Graphics definiert GPU-Verträge und Beschreibungen, aber keine Compiler-Orchestrierung oder native API-Implementierungen.

## **~~Phase 11 – Graphics API Integration & Pipeline Implementation~~**

Ziel: Die neuen Graphics- und Compute-Shader-Verträge in die tatsächliche GPU-Integration überführen.

**Umsetzung:**

- Graphics Integration an die neuen TKE.Graphics Contracts anbinden.
- Native Shader Module Creation etablieren.
- Resource Binding und Resource Layout Translation integrieren.
- Native Pipeline Layouts implementieren.
- Native Graphics Pipeline Creation implementieren.
- Native Compute Pipeline Creation implementieren.
- API-spezifische Pipeline-Validierung integrieren.
- Native Pipeline Management etablieren.
- Native Resource Lifetime und Synchronization berücksichtigen.
- Bestehende Vulkan-Integration entsprechend migrieren.
- Graphics- und Compute-Pipeline-Integration voneinander abgrenzen.
- Bestehende Pipeline Invalidation und Path-basierte Shader-Zuordnung migrieren.

**Ergebnis:**

**Eine funktionierende Graphics- und Compute-Pipeline-Integration auf Basis der neuen Architektur.**

Der Schwerpunkt der initialen Implementierung liegt auf dem tatsächlich vorhandenen und verwendeten Graphics Backend. OpenGL und DX12 werden nicht künstlich vorgezogen, wenn ihre Implementierung in der aktuellen Phase nicht erforderlich ist.

## **~~Phase 12 – Shader Hot Reload & Dependency-aware Updates~~**

Ziel: Shader-Änderungen kontrolliert durch das gesamte Shader System propagieren, ohne funktionierende GPU-Ressourcen unnötig zu beschädigen.

**Umsetzung:**

- Shader Hot Reload Workflow im Shader Module etablieren.
- Asset Change Notifications integrieren.
- Dependency-aware Invalidation implementieren.
- Compilation Generations etablieren.
- Superseded Compilation Requests erkennen.
- Cancellation und stale-result rejection integrieren.
- Hintergrundkompilierung integrieren.
- Artifact Validation vor Publication und Replacement berücksichtigen.
- Program Updates koordinieren.
- Pipeline Invalidation und Replacement koordinieren.
- Render-Thread Replacement etablieren.
- Native Resource Retirement berücksichtigen.
- Last-Known-Good Behavior sicherstellen.
- Fehlgeschlagene Updates ohne unnötige Invalidierung bestehender funktionierender Pipelines behandeln.

**Ergebnis:**

**Ein generation-aware, dependency-aware Shader Hot Reload System.**

Shader-Änderungen werden kontrolliert verarbeitet und nur dann in die laufende GPU-Ausführung übernommen, wenn die aktualisierten Shader und ihre Pipeline-Integration erfolgreich validiert und bereitgestellt werden können.

## **~~Phase 13 – Threading, Lifecycle & Resource Safety~~**

Ziel: Das gesamte Shader System in TKEs Threading-, Lifecycle- und Ownership-Modell integrieren.

**Umsetzung:**

- Shader-System Thread Ownership überprüfen und etablieren.
- Compilation Worker Integration mit dem Engine Worker Pool umsetzen.
- Unkontrollierte Task-basierte Scheduling-Mechanismen entfernen, sofern sie dem Engine-Modell widersprechen.
- Thread-safe Registry Operations etablieren.
- Artifact Publication und Program Updates kontrolliert implementieren.
- GPU Resource Operations mit Graphics Thread Ownership koordinieren.
- Native Resource Destruction und Deferred Retirement integrieren.
- Lifecycle Integration vollständig umsetzen.
- Build → Config → Wire → Validate → Activate → Runtime → Shutdown → Dispose berücksichtigen.
- Compiler Resource Lifetime integrieren.
- Pending Compilation Work beim Shutdown kontrollieren.
- Shader Watchers, Registries und Program Lifetime berücksichtigen.
- Fehlerhafte Lifecycle-Übergänge und unkontrollierte Ressourcenfreigaben verhindern.

**Ergebnis:**

**Ein vollständig in den Engine-Lifecycle und das Threading-Modell integriertes Shader System.**

## **~~Phase 14 – Developer API & Workflow~~**

Ziel: Shader-System-Funktionalitäten für Engine- und Game-Developer zugänglich machen.

**Umsetzung:**

- Public Shader API auf Basis der etablierten Domain und Program Architecture entwickeln.
- Shader Program Access etablieren.
- Graphics Program Workflow etablieren.
- Compute Program Workflow etablieren.
- Artifact- und Variant-Zugriff über geeignete API-Mechanismen ermöglichen.
- Shader-Konfiguration und Compilation Requests abstrahieren.
- Entwicklerfreundliche Shader-Registrierung und Nutzung etablieren.
- Shader System API von konkreten Compiler-Technologien isolieren.
- Native Graphics API Details aus der grundlegenden Shader API fernhalten.
- CyA und bestehende Engine Consumer auf die neue API migrieren.
- Bestehende Shader Consumer und Render-Systeme entsprechend anpassen.

**Ergebnis:**

**Eine konsistente, zugängliche und erweiterbare Shader API.**

Engine- und Game-Developer können Shader nutzen, ohne sich im normalen Workflow mit Compiler-Wrappern oder Native GPU Objects auseinandersetzen zu müssen.

## **~~Phase 15 – Integration, Stabilization & Architectural Verification~~**

Ziel: Das gesamte Rework gegen die Foundation überprüfen und die neue Architektur stabilisieren.

**Umsetzung:**

- Bestehende Shader Consumer vollständig überprüfen.
- Engine Shader Assets migrieren.
- CyA Shader Assets und Shader Consumer migrieren.
- Graphics und Compute Workflows überprüfen.
- Compilation und Artifact Management überprüfen.
- Reflection und Validation überprüfen.
- Hot Reload unter realistischen Szenarien überprüfen.
- Threading und Lifecycle Verhalten überprüfen.
- Compiler-Integration und Capability Handling überprüfen.
- Architectural Ownership und Dependency Boundaries überprüfen.
- Bestehende transitional implementations entfernen.
- Unnötige Legacy Shader Structures entfernen.
- Dokumentation und Architekturentscheidungen aktualisieren.
- Verbleibende Probleme, Einschränkungen und zukünftige Aufgaben dokumentieren.
- Bei Shader Source Unit und ShaderSourceContracts, die Klassen alle splitten, viele Klassen oder Interfaces sind in einer Klasse, dass sollte besser in einzelne Dateien umgewandelt werden
- Allgemein in Internal gucken, weil es eigentlich eine Klassenfreie zone ist und es eigentlich mehr auf internal oder struct und andere 
- ShaderModule hat falsche verantwortungen von Methoden, da sind methoden die eigentlich unter ShaderSource aka TKE.Module.Shader gehören. Anstatt im Orchestrator vom Shader.
- ```csharp
          private bool RecomposeChangedDefinitions(
            string shaderKey,
            ShaderArtifactId previousArtifact,
            ShaderArtifactId currentArtifact,
            long generation)
        {
            ShaderStage stage = new ShaderStageResolver().Resolve(shaderKey);
            var programs = new Dictionary<ShaderProgramId, IShaderProgramDefinition>();
            foreach (IShaderProgramDefinition definition in ProgramDefinitions.FindByArtifact(previousArtifact))
                programs[definition.Id] = ReplaceArtifact(definition, stage, currentArtifact);
            foreach (IShaderProgramDefinition definition in ProgramDefinitions.FindByArtifact(currentArtifact))
                programs[definition.Id] = definition;

            var programIds = programs.Keys.ToArray();
            var programCandidates = new List<ShaderProgramId>();
            foreach (ShaderProgramId id in programIds)
            {
                ShaderProgramCompositionResult result = ProgramComposer.ComposeCandidate(programs[id], generation);
                if (!result.Succeeded || result.Program is null)
                {
                    foreach (ShaderProgramId candidateId in programCandidates)
                        _runtimeState!.RejectProgramCandidate(candidateId, generation);
                    return false;
                }
                programCandidates.Add(id);
            }

            var variants = new Dictionary<ShaderProgramVariantId, ShaderProgramVariantDefinition>();
            foreach (ShaderProgramId programId in programIds)
                foreach (ShaderProgramVariantDefinition definition in VariantDefinitions.FindByProgram(programId))
                    variants[definition.Id] = ReplaceArtifact(definition, stage, currentArtifact);
            foreach (ShaderProgramVariantDefinition definition in VariantDefinitions.FindByArtifact(previousArtifact))
                variants[definition.Id] = ReplaceArtifact(definition, stage, currentArtifact);

            var variantCandidates = new List<ShaderProgramVariantId>();
            foreach (ShaderProgramVariantDefinition definition in variants.Values)
            {
                ShaderProgramVariantCompositionResult result = ProgramVariantComposer.ComposeCandidate(definition, generation);
                if (!result.Succeeded || result.Variant is null)
                {
                    foreach (ShaderProgramId candidateId in programCandidates)
                        _runtimeState!.RejectProgramCandidate(candidateId, generation);
                    foreach (ShaderProgramVariantId candidateId in variantCandidates)
                        _runtimeState!.RejectVariantCandidate(candidateId, generation);
                    return false;
                }
                variantCandidates.Add(definition.Id);
            }

            foreach (ShaderProgramId id in programCandidates)
                if (!_runtimeState!.TryActivateProgramCandidate(id, generation)) return false;
            foreach (ShaderProgramVariantId id in variantCandidates)
                if (!_runtimeState!.TryActivateVariantCandidate(id, generation)) return false;
            foreach (ShaderProgramId id in programCandidates)
                ProgramDefinitions.Register(programs[id]);
            foreach (ShaderProgramVariantDefinition definition in variants.Values)
                VariantDefinitions.Register(definition);
            return true;
        }

        private static IShaderProgramDefinition ReplaceArtifact(IShaderProgramDefinition definition, ShaderStage stage, ShaderArtifactId artifact)
        {
            var references = definition.Artifacts.Select(reference =>
                reference.Stage == stage ? new ShaderProgramArtifactReference(stage, artifact) : reference);
            return definition.Kind == ShaderProgramKind.Compute
                ? new ComputeShaderProgramDefinition(definition.Id, references, definition.Label)
                : new GraphicsShaderProgramDefinition(definition.Id, references, definition.Label);
        }

        private static ShaderProgramVariantDefinition ReplaceArtifact(ShaderProgramVariantDefinition definition, ShaderStage stage, ShaderArtifactId artifact)
            => new(definition.Id, definition.Program,
                definition.Assignments.Select(assignment => assignment.Stage == stage
                    ? new ShaderProgramVariantAssignment(stage, assignment.Variant, artifact)
                    : assignment), definition.Label);
  ```
- ISHADER wurde mit REINEM SOURCE CODE verschüttelt, dass ist Code das gehört zu TKE.Module.Shader in eigene Namespaces bzw Klassen und dann über Shader Facade die SCHnittstelle rüber zum Interface IShader oder einem Interface was vom IShader rein Implementiert wird.
- ```csharp
          ShaderRegistrationResult<ShaderProgram> RegisterGraphicsProgram(
            GraphicsShaderProgramDefinition definition)
            => throw new NotSupportedException("This shader handle does not expose a shader registry.");

        ShaderRegistrationResult<ShaderProgram> RegisterComputeProgram(
            ComputeShaderProgramDefinition definition)
            => throw new NotSupportedException("This shader handle does not expose a shader registry.");

        bool TryGetProgram(ShaderProgramId id, out ShaderProgram program)
        {
            program = null!;
            return false;
        }

        ShaderRegistrationResult<ShaderProgramVariant> RegisterVariant(
            ShaderProgramVariantDefinition definition)
            => throw new NotSupportedException("This shader handle does not expose a shader registry.");

        bool TryGetVariant(ShaderProgramVariantId id, out ShaderProgramVariant variant)
        {
            variant = null!;
            return false;
        }

        ShaderDiagnostics GetDiagnostics(ShaderResourceId resource)
            => ShaderDiagnostics.Empty;
    }

    public readonly record struct ShaderProgramId
    {
        public ShaderProgramId(string value)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            Value = value;
        }
        public string Value { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(Value);
        public static implicit operator ShaderProgramId(string value) => new(value);
        public override string ToString() => Value ?? string.Empty;
    }

    public readonly record struct ShaderProgramVariantId
    {
        public ShaderProgramVariantId(string value)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            Value = value;
        }
        public string Value { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(Value);
        public static implicit operator ShaderProgramVariantId(string value) => new(value);
        public override string ToString() => Value ?? string.Empty;
    }

    public readonly record struct ShaderResourceId(string Value)
    {
        public bool IsValid => !string.IsNullOrWhiteSpace(Value);
        public static implicit operator ShaderResourceId(string value) => new(value);
        public override string ToString() => Value ?? string.Empty;
    }
    
    public sealed record ShaderStageSource
    {
        public ShaderStageSource(string path, string entryPoint = "main")
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
            Path = path;
            EntryPoint = entryPoint;
        }
        public string Path { get; }
        public string EntryPoint { get; }
    }

    public sealed record GraphicsShaderProgramDefinition(
        ShaderProgramId Id,
        ShaderStageSource Vertex,
        ShaderStageSource Fragment,
        IReadOnlyList<ShaderStageSource>? OptionalStages = null,
        string? Label = null,
        ShaderCompilationConfiguration? Configuration = null);

    public sealed record ComputeShaderProgramDefinition(
        ShaderProgramId Id,
        ShaderStageSource Compute,
        string? Label = null,
        ShaderCompilationConfiguration? Configuration = null);

    public sealed record ShaderCompilationConfiguration(
        ShaderOptimizationLevel Optimization = ShaderOptimizationLevel.None,
        bool GenerateDebugInfo = false,
        bool WarningsAsErrors = false,
        IReadOnlyDictionary<string, string>? Defines = null);

    public sealed record ShaderVariantConfiguration(
        IReadOnlyDictionary<string, string>? Defines = null)
    {
        public IReadOnlyDictionary<string, string> Values { get; } =
            new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(
                new Dictionary<string, string>(Defines ?? new Dictionary<string, string>(), StringComparer.Ordinal));
    }

    public sealed record ShaderProgramVariantDefinition(
        ShaderProgramId ProgramId,
        ShaderProgramVariantId VariantId,
        ShaderVariantConfiguration Configuration,
        string? Label = null);

    public sealed record ShaderDiagnostic(
        ShaderDiagnosticSeverity Severity,
        string Code,
        string Message,
        ShaderStageKind? Stage = null,
        int? Line = null,
        int? Column = null);

    public sealed class ShaderDiagnostics
    {
        public static ShaderDiagnostics Empty { get; } = new(Array.Empty<ShaderDiagnostic>());
        public ShaderDiagnostics(IEnumerable<ShaderDiagnostic> values) => Values = values.ToArray();
        public IReadOnlyList<ShaderDiagnostic> Values { get; }
        public bool HasErrors => Values.Any(static value => value.Severity == ShaderDiagnosticSeverity.Error);
    }

    public sealed class ShaderRegistrationResult<T> where T : class
    {
        private ShaderRegistrationResult(bool succeeded, T? resource, IEnumerable<ShaderDiagnostic> diagnostics)
        {
            Succeeded = succeeded;
            Resource = resource;
            Diagnostics = new ShaderDiagnostics(diagnostics);
        }
        public bool Succeeded { get; }
        public T? Resource { get; }
        public ShaderDiagnostics Diagnostics { get; }
        public static ShaderRegistrationResult<T> Success(T resource) => new(true, resource, Array.Empty<ShaderDiagnostic>());
        public static ShaderRegistrationResult<T> Failure(IEnumerable<ShaderDiagnostic> diagnostics) => new(false, null, diagnostics);
    }

    public interface IShaderProgram
    {
        ShaderProgramId Id { get; }
        ShaderProgramKind Kind { get; }
        string? Label { get; }
        IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> Stages { get; }
        ShaderResourceStatus Status { get; }
        ShaderDiagnostics Diagnostics { get; }
    }

    public interface IShaderProgramVariant
    {
        ShaderProgram Program { get; }
        ShaderProgramVariantId Id { get; }
        ShaderVariantConfiguration Configuration { get; }
        string? Label { get; }
        ShaderResourceStatus Status { get; }
        ShaderDiagnostics Diagnostics { get; }
        IReadOnlyDictionary<ShaderStageKind, string> ArtifactIds { get; }
    }

    public sealed class ShaderProgram : IShaderProgram
    {
        public ShaderProgram(ShaderProgramId id, ShaderProgramKind kind, string? label, IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> stages)
        {
            Id = id; Kind = kind; Label = label; Stages = new System.Collections.ObjectModel.ReadOnlyDictionary<ShaderStageKind, ShaderStageSource>(new Dictionary<ShaderStageKind, ShaderStageSource>(stages));
        }
        public ShaderProgramId Id { get; }
        public ShaderProgramKind Kind { get; }
        public string? Label { get; }
        public IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> Stages { get; }
        public ShaderResourceStatus Status { get; internal set; } = ShaderResourceStatus.Active;
        public ShaderDiagnostics Diagnostics { get; internal set; } = ShaderDiagnostics.Empty;
    }

    public sealed class ShaderProgramVariant : IShaderProgramVariant
    {
        public ShaderProgramVariant(ShaderProgram program, ShaderProgramVariantId id, ShaderVariantConfiguration configuration, string? label,
            IReadOnlyDictionary<ShaderStageKind, string>? artifactIds = null)
        { Program = program; Id = id; Configuration = configuration; Label = label; ArtifactIds = new System.Collections.ObjectModel.ReadOnlyDictionary<ShaderStageKind, string>(new Dictionary<ShaderStageKind, string>(artifactIds ?? new Dictionary<ShaderStageKind, string>())); }
        public ShaderProgram Program { get; }
        public ShaderProgramVariantId Id { get; }
        public ShaderVariantConfiguration Configuration { get; }
        public string? Label { get; }
        public ShaderResourceStatus Status { get; internal set; } = ShaderResourceStatus.Active;
        public ShaderDiagnostics Diagnostics { get; internal set; } = ShaderDiagnostics.Empty;
        public IReadOnlyDictionary<ShaderStageKind, string> ArtifactIds { get; }
    }
  ```

gehören in eigene Enums Dateien anstatt zusammen aber werden von IShader implementiert

```csharp
    public enum ShaderStageKind
    {
        Vertex,
        Fragment,
        Geometry,
        TessellationControl,
        TessellationEvaluation,
        Compute
    }

    public enum ShaderProgramKind { Graphics, Compute }
    public enum ShaderResourceStatus { Registered, Active, Candidate, Failed, Unsupported }
    public enum ShaderOptimizationLevel { None, Size, Performance }
    public enum ShaderDiagnosticSeverity { Info, Warning, Error }
```


**Ergebnis:**

**Ein vollständig integriertes, überprüftes und stabilisiertes Shader System entsprechend der SHADER REWORK Foundation.**

# **Was ausdrücklich nicht Bestandteil dieser initialen Implementierungsphasen ist**

Damit OpenCode nicht aus einer Architekturvorgabe einen unkontrollierten Großumbau macht:

| Thema                             | Behandlung                                                                                              |
| --------------------------------- | ------------------------------------------------------------------------------------------------------- |
| DXC vollständig implementieren    | Vorbereiten, aber nur implementieren, wenn die Phase bzw. vorhandene Anforderungen es notwendig machen. |
| OpenGL vollständig implementieren | Nicht automatisch Bestandteil des initialen Reworks.                                                    |
| DX12 vollständig implementieren   | Nicht automatisch Bestandteil des initialen Reworks.                                                    |
| Raytracing                        | Architektonisch berücksichtigen, nicht implementieren.                                                  |
| Mesh / Task Shaders               | Architektonisch berücksichtigen, nicht implementieren.                                                  |
| Modding Shader System             | Future consideration, kein initialer Implementierungsauftrag.                                           |
| Disk Cache                        | Architektur vorbereiten, Implementierung bei Bedarf separat.                                            |
| Vollständiges GPU Voxel Meshing   | Shader System stellt die Grundlage bereit, Meshing selbst gehört nicht zum Rework.                      |
| Renderer-Neubau                   | Nur notwendige Anpassungen an Shader-Integration und Consumer.                                          |
| Komplettes Graphics Rework        | Nicht Bestandteil, sofern die neue Shader-Architektur keine konkret notwendigen Änderungen verlangt.    |

# **Regeln für OpenCode bei jeder Phase**

Diese Regeln sollten Bestandteil jedes einzelnen Phase-Prompts sein und nicht nur in der Foundation stehen.

1. **Foundation Compliance:** Die gesamte Foundation ist verbindliche Architekturvorgabe. Die aktuelle Phase darf ihr nicht widersprechen.
2. **Phase Scope:** Ausschließlich die Aufgaben der aktuellen Phase implementieren. Keine vorgezogenen Folgephasen.
3. **Repository Verification:** Bestehenden Code, Verträge und Abhängigkeiten vor Änderungen überprüfen.
4. **Architectural Ownership:** Keine Verantwortlichkeiten in fremde Module verschieben, nur weil die Implementierung dort einfacher wäre.
5. **No Premature Abstraction:** Keine unnötigen Projekte, Interfaces, Services oder generischen Frameworks erstellen.
6. **No Silent Decisions:** Wesentliche Architekturentscheidungen, die nicht durch die Foundation gedeckt sind, müssen aufgezeigt und begründet werden.
7. **No Unnecessary Legacy:** Transitional Implementierungen nicht dauerhaft konservieren, wenn sie im Scope der Phase ersetzt werden.
8. **Compatibility:** Bestehende Consumer und Funktionalitäten berücksichtigen. Breaking Changes innerhalb des Engine-Reworks sind zulässig, müssen aber bewusst umgesetzt und migriert werden.
9. **Verification:** Builds, Tests und relevante Prüfungen durchführen, soweit technisch möglich.
10. **Review Report:** Nach Abschluss einen strukturierten Bericht liefern, der Implementierung, geänderte Projekte, Architekturentscheidungen, Tests, verbleibende Probleme und Abweichungen zur Foundation umfasst.
11. **Stop After Phase:** Nach Abschluss der aktuellen Phase stoppen. Keine nächste Phase automatisch starten.
12. **Review Gate:** Die nächste Phase beginnt erst nach deinem ausdrücklichen Auftrag.

## **Meine Empfehlung für die tatsächliche Reihenfolge**

**Jetzt bereit für die Umsetzung.**

Die Foundation bleibt das übergeordnete Dokument. Die 16 Phasen sind daraus abgeleitete, einzeln ausführbare Implementierungsaufträge.

**Phase 0**

Baseline & Vorbereitung

Als Erstes

OpenCode verifiziert zunächst den tatsächlichen Ist-Zustand und erstellt die Grundlage für den Umbau. Noch keine Architekturveränderungen.

Ich würde die Phasen genau so als Ausgangspunkt nehmen. Phase 0 ist dabei kein unnötiger Bürokratie-Schritt: Wir haben zwar bereits einen Audit-Bericht, aber OpenCode muss die aktuelle Repository-Situation für den konkreten Implementierungszeitpunkt noch einmal verifizieren.

Danach beginnt Phase 1 mit den tatsächlichen strukturellen Änderungen.

Damit haben wir endlich eine klare Route für **SHADER REWORK**, die wir nicht jedes Mal neu erfinden müssen.

---

# Todo - die mir aufgefallen sind











































































# Zwischenbericht nach Phase 5

## A. Projektkontext

TKingEngine ist eine modulare Game Engine mit getrennten Schichten für:

```
TKE.API
TKE.Internal
TKE.Composition
TKE.Core
TKE.Modules
TKE.Graphics
TKE.Infrastructure
TKE.Root
```

Das Shader Rework etabliert ein compiler- und backend-neutrales Shader System.

Grundprinzipien:

- Assets besitzen generische Asset-Auflösung und Source-Zugriff.
- Das Shader Module besitzt Shader-Workflow und Orchestrierung.
- Compilerimplementierungen liegen in Infrastructure.
- Graphics verarbeitet Artefakte und GPU-Ressourcen.
- Root/Composition übernimmt Wiring.
- Vulkan-, Shaderc- und Silk.NET-Typen dürfen nicht in neutrale Shader-Verträge gelangen.

---

## B. Roadmap-Stand

### Phase 1 – Shader Ownership & Structural Separation

Abgeschlossen.

Wichtige Ergebnisse:

- Shader-Hot-Reload liegt im Shader Module.
- `AssetsModule` besitzt keine Shader-Hot-Reload-Orchestrierung.
- Shaderc wird über neutrale Verträge verdrahtet.
- Root/Composition übernimmt Compiler-Wiring.

### Phase 2 – Shader Domain & Core Contracts

Abgeschlossen.

Vorhandene Domain-Konzepte:

```
ShaderSourceAsset
ShaderSourceUnit
ShaderCompilationRequest
ShaderArtifact
ShaderProgram
ShaderVariant
ShaderPipeline
```

Domain-Verträge liegen in:

```
TKingEngine.Internal/Shader/Domain/
```

### Phase 3 – Compiler Integration & Capability Model

Abgeschlossen.

Vorhanden:

```
IShaderCompiler
ShaderCompilerIdentity
ShaderCompilerDescriptor
ShaderCompilerCapabilities
ShaderCapabilityAssessment
ShaderCompilationResult
ShaderDiagnostic
```

Shaderc liegt in:

```
TKingEngine.Infrastructure/ShaderCompiler/Shaderc/ShadercShaderCompiler.cs
```

### Phase 4 – Source Processing & Dependency Model

Abgeschlossen.

Vorhanden:

```
TKingEngine.Internal/Shader/Source/ShaderSourceContracts.cs
```

Implementierungen:

```
TKingEngine.Modules/Shader/Source/ShaderSourceResolver.cs
TKingEngine.Modules/Shader/Source/GlslShaderSourceProcessor.cs
TKingEngine.Modules/Shader/Source/ShaderSourceProcessorRegistry.cs
TKingEngine.Modules/Shader/Source/ShaderDependencyGraph.cs
TKingEngine.Modules/Shader/Source/ShaderSourceProcessingService.cs
```

Unterstützt werden:

- Raw-/Processed Source Units,
- logische Source-Auflösung,
- relative Referenzen,
- `engine://`- und `game://`-Pfade,
- GLSL Include/Import-Erkennung,
- direkte und transitive Dependencies,
- Zykluserkennung,
- Processing Diagnostics.

### Phase 5 – Compilation Request & Compilation Workflow

Abgeschlossen.

Implementiert:

```
ShaderCompilationRequestValidator
ShaderCompilerRegistry
ShaderCompilerResolver
ShaderCompilationService
ShaderCompilationStatus
ShaderDiagnosticOrigin
```

Die nächste Roadmap-Phase ist Phase 6.

---

## C. Aktueller Datenfluss

```
Logical Shader Path
    ↓
ShaderSourceProcessingService
    ↓
Raw Source Unit
    ↓
Include/Import Processing
    ↓
Dependency Graph
    ↓
Processed Source Unit
    ↓
ShaderCompilationRequest
    ↓
ShaderCompilationRequestValidator
    ↓
ShaderCompilerRegistry
    ↓
ShaderCompilerResolver
    ↓
Capability Assessment
    ↓
deterministische Compiler Selection
    ↓
IShaderCompiler.Compile(...)
    ↓
ShaderCompilationResult
    ↓
CompiledShaderArtifact-Kompatibilitätsadapter
    ↓
ShaderRegistry
```

---

## D. Aktuelle Verantwortlichkeiten

### `ShaderLoader`

Pfad:

```
TKingEngine.Modules/Shader/Loader/ShaderLoader.cs
```

Verantwortung:

- Source Processing anfordern,
- Compilation Request erstellen,
- `IShaderCompilationService` aufrufen,
- bestehende `.spv`-Fallback-Logik erhalten,
- Artifact-Kompatibilitätsbridge verwenden,
- Shader Registry aktualisieren.

Der Loader kennt keinen konkreten Shaderc-Typ mehr.

### `ShaderCompilationService`

Pfad:

```
TKingEngine.Modules/Shader/Compilation/ShaderCompilationService.cs
```

Verantwortung:

- Cancellation prüfen,
- Request validieren,
- Compiler auflösen,
- Capability Assessment,
- Compiler ausführen,
- Result und Diagnostics normalisieren,
- finalen Status bereitstellen.

### `ShaderCompilationRequestValidator`

Pfad:

```
TKingEngine.Modules/Shader/Compilation/ShaderCompilationRequestValidator.cs
```

Validiert:

- Request Identity,
- Processed Source Unit,
- Source Unit Identity,
- Stage,
- Entry Point,
- Target,
- Options.

### `ShaderCompilerRegistry`

Pfad:

```
TKingEngine.Modules/Shader/Compilation/ShaderCompilerRegistry.cs
```

Verwaltet mehrere neutrale `IShaderCompiler`-Implementierungen in Registrierungsreihenfolge.

### `ShaderCompilerResolver`

Pfad:

```
TKingEngine.Modules/Shader/Compilation/ShaderCompilerResolver.cs
```

Wählt den ersten vollständig kompatiblen verfügbaren Compiler anhand von:

- Availability,
- Language,
- Version,
- Stage,
- Target,
- Format,
- Entry Point,
- Options.

### Shaderc Wrapper

Pfad:

```
TKingEngine.Infrastructure/ShaderCompiler/Shaderc/ShadercShaderCompiler.cs
```

Verantwortung:

- native Shaderc-Initialisierung,
- native Compilation,
- Shaderc-Options,
- Stage-Mapping,
- native Diagnostics,
- Ressourcenfreigabe.

### Root/Composition

`ShaderModule` erhält den konkreten `IShaderCompiler` vom Root-Wiring und baut daraus intern Registry, Resolver und Compilation Service.

Root führt keine fachliche Compiler-Auswahl durch.

---

## E. Wichtige Architekturentscheidungen

- Der Compiler erhält den vollständigen `IShaderCompilationRequest`.
- Die Processed Source Unit ist für den ausführbaren Workflow verpflichtend.
- Requests ohne Processed Source Unit bleiben nur aus Kompatibilitätsgründen möglich und werden als `Invalid` abgewiesen.
- Compiler-Auswahl erfolgt im Shader Module.
- Compiler-Auswahl erfolgt deterministisch in Registrierungsreihenfolge.
- Teilweise kompatible Compiler werden nicht ausgewählt.
- Unsupported Requests erhalten den Status `Unsupported`.
- Cancellation erhält den Status `Cancelled`.
- Native Compilerfehler erhalten den Status `Failed`.
- Strukturell ungültige Requests erhalten den Status `Invalid`.
- Erfolgreiche Ergebnisse müssen Artifact und Compiler Identity enthalten.
- Infrastructure liefert konkrete Compiler-Ausführung.
- Graphics und Artifact Registry wurden nicht neu aufgebaut.
- Artifact-Kompatibilitätsbrücken bleiben transitional.

---

## F. Repository-Zustand

```
Branch: dev
HEAD:   f9882b8 – Shader rework Phase 4
```

Tests:

```
612 erfolgreich
0 Fehler
```

Solution-Build:

```
0 Fehler
0 Warnungen
```

Zum Abschluss waren zusätzlich folgende Dokumentationsänderungen im Working Tree sichtbar und wurden nicht verändert:

```
TKingEngine.Documentation/.obsidian/workspace.json
TKingEngine.Documentation/API/Obsidian/Personal/Moltivation/Moltivation.md
TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Rework-Phase.md
```

Keine Commits oder Pushes wurden durchgeführt.

---

## G. Offene Punkte und Risiken

Bewusst offen:

- Artifact Registry und Cache,
- Artifact Identity über Source Content und Dependencies,
- vollständiger Compilation Workflow mit Scheduling,
- asynchrone Worker,
- Generation Tracking,
- dependency-aware Hot Reload,
- vollständige Option-Unterstützung in Shaderc,
- DXC,
- Program Composition,
- Variant Lifecycle,
- Reflection,
- Graphics Pipeline Contracts.

Technische Einschränkung:

- Ein bereits laufender nativer Shaderc-Compile-Aufruf kann nicht zuverlässig durch den Cancellation Token unterbrochen werden.
- Cancellation wird vor und nach nativen Phasen kontrolliert und bei `OperationCanceledException` als `Cancelled` normalisiert.

---

## H. Nächster Arbeitsschritt

Laut Roadmap steht als Nächstes an:

```
Phase 6 – Artifact Identity, Registry & Management
```

Phase 6 soll sich mit Folgendem beschäftigen:

- immutable Artifact Identity,
- Identitätsrelevante Compilation Inputs,
- Artifact Registry,
- mehrere Artifacts pro Source/Stage/Entry Point,
- Artifact Publication,
- Cache-Vorbereitung.

Vor Beginn von Phase 6 sollten erneut geprüft werden:

- der aktuelle Repository-Zustand,
- die Phase-5-Result-Struktur,
- die bestehende `CompiledShaderArtifact`-Kompatibilitätsbridge,
- die path-/stage-basierte Shader Registry,
- die Bedeutung von Compiler Identity und Processed Source Dependencies für Artifact Identity.

Phase 6 darf nicht automatisch begonnen werden.

---

## I. Hinweise für den nächsten Chat

Phase 5 ist abgeschlossen.

Der aktuelle Zustand soll vor weiterer Arbeit anhand dieses Handoffs und des tatsächlichen Repository-Codes verifiziert werden. Frühere Berichte dürfen nicht ungeprüft als aktueller Codezustand behandelt werden.

Der etablierte Ablauf soll beibehalten werden:

```
Analyse
→ gemeinsame Bewertung
→ Implementierungsprompt
→ Umsetzung
→ Tests und Build
→ gemeinsame Prüfung
```

Die nächste Analyse soll zunächst den tatsächlichen Phase-5-Stand prüfen und anschließend ausschließlich den freigegebenen Scope der nächsten Roadmap-Phase behandeln.

---

## J. Phase-6-Implementierungsstand

Phase 6 etabliert `ShaderArtifact` als kanonisches, technologieunabhängiges Artifact-Modell.
Die endgültige Artifact Identity wird im Shader Module aus dem verarbeiteten Source-Inhalt,
Compilation Target, Stage, Entry Point, Options und Compiler-Identität deterministisch berechnet.
Request IDs, Pfade und Zeitstempel sind nicht Bestandteil der Identity.

Compiler- und Source-Provenance werden als immutable Artifact-Metadaten snapshot-basiert am Artifact
gespeichert. Transitive Dependency-Informationen dienen der Nachvollziehbarkeit und sind nicht
automatisch Teil der Artifact Identity.

Die Artifact Registry verwaltet Artifacts primär über `ShaderArtifactId` und führt zusätzliche
Indizes für Source Assets, Source Units und Shader Stages. Path-/Stage-basierte Zugriffe bleiben
als transitionaler Graphics-Kompatibilitätszugriff erhalten.

Die Publication akzeptiert ausschließlich erfolgreiche Compilation-Ergebnisse. Fehlgeschlagene,
ungültige, nicht unterstützte oder abgebrochene Ergebnisse werden nicht veröffentlicht und können
kein bestehendes gültiges Artifact ersetzen.

Nicht Bestandteil dieser Phase sind Artifact-Caches, persistente Speicherung, Generation Tracking,
asynchrone Worker, dependency-aware Hot Reload, Program Composition, Reflection und Graphics-Pipeline-
Migration.


# Zwischenbericht Phase 10

Phase 10 wurde innerhalb des freigegebenen Scopes umgesetzt.

Implementiert wurden additive, backend-neutrale TKE.Graphics-Verträge für:

- Shader Module Descriptions
- Resource Bindings
- Resource Layouts
- Pipeline Layouts
- Graphics Pipeline Descriptions
- Compute Pipeline Descriptions
- Graphics-/Compute-spezifische Pipeline States
- deterministische Layout- und Pipeline-Fingerprints
- logische Resource-Kompatibilität
- getrennte Push-Constant-Anforderungen

Die bestehende path- und Vulkan-basierte Übergangsarchitektur wurde nicht migriert oder umgebaut.

---

## 1. Repository-Status

### Ausgangszustand

```
Branch: dev
HEAD:   e06aa25 – Shader Rework Phase 9
Remote: origin/dev
```

Der Branch war:

```
ahead 4
```

Zu Beginn bestand bereits eine lokale Änderung an:

```
TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Rework-Phase.md
```

Diese Datei wurde nicht verändert, zurückgesetzt oder bereinigt.

### Aktueller Working Tree

Phase-10-Dateien:

```
?? TKingEngine.Graphics/Shader/
?? TKingEngine.Test/Graphics/Shader/
?? TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Graphics Pipeline Contracts-Phase.md
```

Weiterhin vorhanden:

```
M TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Rework-Phase.md
M TKingEngine.Documentation/.obsidian/workspace.json
```

Die bestehende persönliche Roadmap-Datei wurde nicht überschrieben.

Keine Commits oder Pushes wurden durchgeführt.

---

## 2. Implementierte Dateien

### Neue Graphics-Contracts

```
TKingEngine.Graphics/Shader/GraphicsShaderModuleDescription.cs
TKingEngine.Graphics/Shader/Binding/GraphicsResourceBindingDescription.cs
TKingEngine.Graphics/Shader/Binding/GraphicsResourceLayoutDescription.cs
TKingEngine.Graphics/Shader/Pipeline/GraphicsPipelineLayoutDescription.cs
TKingEngine.Graphics/Shader/Pipeline/GraphicsPipelineState.cs
TKingEngine.Graphics/Shader/Pipeline/GraphicsPipelineDescriptionContracts.cs
```

### Neue Tests

```
TKingEngine.Test/Graphics/Shader/GraphicsShaderPipelineContractTests.cs
```

### Neue Dokumentation

```
TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Graphics Pipeline Contracts-Phase.md
```

Bestehende Graphics- und Vulkan-Dateien wurden nicht migriert.

---

## 3. Shader Module Description

Neu:

```
GraphicsShaderModuleDescription
```

Enthalten sind:

```
ShaderArtifactId
ShaderArtifactFormat
ShaderStage
EntryPoint
```

Die Stage- und Entry-Point-Werte sind immutable Snapshots des zugrunde liegenden Artifacts.

Sie sind keine zweite unabhängige Quelle für Shader-Wahrheit.

Das Modell:

- führt keine Compilation durch
- kennt keinen Compiler
- kennt kein SPIR-V Parsing
- enthält keine nativen GPU Handles
- erstellt keine GPU-Ressource

Das bestehende:

```
GraphicsShaderModule
```

bleibt als separates Runtime-/GPU-Objekt bestehen und wurde nicht in eine Description umgewandelt.

---

## 4. Resource Binding Contracts

Neu eingeführt:

```
GraphicsResourceBindingKey
GraphicsResourceBindingDescription
GraphicsResourceKind
GraphicsResourceAccess
GraphicsResourceLayoutRequirement
GraphicsPushConstantRequirement
```

## 4.1 Binding Key

```
LogicalSet
Binding
```

Die Zuordnung ist backend-neutral und enthält keine Vulkan- oder OpenGL-Typen.

## 4.2 Resource Kind

Unterstützt werden:

```
UniformBuffer
StorageBuffer
SampledImage
StorageImage
Sampler
CombinedImageSampler
TexelBuffer
InputAttachment
AccelerationStructure
Opaque
```

## 4.3 Weitere Informationen

Ein Binding kann zusätzlich beschreiben:

```
Stage Visibility
Access Requirements
Array Count
Runtime Array
Resource Layout Requirement
```

## 4.4 Push Constants

Push Constants werden ausdrücklich getrennt modelliert:

```
GraphicsPushConstantRequirement
```

Sie sind keine gewöhnlichen Descriptor-/Binding-Einträge.

---

## 5. Resource Layout Description

Neu:

```
GraphicsResourceLayoutDescription
```

Das neue Modell ist von den bestehenden Runtime-Typen getrennt:

```
GraphicsResourceSet
GraphicsResourceLayout
```

Die bestehenden Runtime-Typen bleiben unverändert und behalten ihre bisherige Verantwortung für konkrete Laufzeit-Ressourcen.

Das neue statische Layout-Modell enthält:

```
GraphicsResourceBindingDescription[]
GraphicsPushConstantRequirement[]
Fingerprint
```

## 5.1 Kompatible gemeinsame Bindings

Mehrere Stages können dieselbe logische Ressource verwenden.

Beispiel:

```
Vertex:
  Set 0 / Binding 1 / UniformBuffer

Fragment:
  Set 0 / Binding 1 / UniformBuffer
```

Solche Bindings werden in einem Layout zusammengeführt und ihre Stage Visibility wird vereinigt.

## 5.2 Binding-Konflikte

Ein Konflikt wird erkannt, wenn dieselbe Position inkompatible Anforderungen besitzt, beispielsweise:

```
Vertex:
  Set 0 / Binding 1 / UniformBuffer

Fragment:
  Set 0 / Binding 1 / CombinedImageSampler
```

Ebenso werden Konflikte erkannt bei:

- unterschiedlichem Access
- unterschiedlicher Array-Konfiguration
- Runtime Array versus Fixed Array
- abweichenden Layout Requirements

## 5.3 Push-Constant-Prüfung

Push-Constant-Ranges werden auf:

- positive Größe
- gültigen Offset
- Stage Visibility
- Überlappungen

geprüft.

Überlappende Ranges werden abgewiesen.

---

## 6. Resource Layout Fingerprint

`GraphicsResourceLayoutDescription` berechnet einen deterministischen Fingerprint aus:

```
sortierten Binding Keys
Resource Kind
Access Requirements
Array Count
Runtime Array
Stage Visibility
Push Constant Ranges
```

Der Fingerprint ist unabhängig von:

- Einfügereihenfolge
- Dictionary-Reihenfolge
- Debug Labels
- nativen Handles
- Backend-Typen

Format:

```
sha256:<lowercase-hexadecimal-hash>
```

Resource Layout Identity und Pipeline Layout Identity bleiben getrennt.

---

## 7. Pipeline Layout Description

Neu:

```
PipelineLayoutDescription
```

Das Modell kombiniert:

```
GraphicsResourceLayoutDescription[]
GraphicsPushConstantRequirement[]
```

und berechnet daraus einen eigenen Pipeline-Layout-Fingerprint.

Damit bleiben getrennt:

```
Resource Layout Fingerprint
Pipeline Layout Fingerprint
```

Ein Pipeline Layout enthält keine:

- Vulkan Descriptor Set Layouts
- Vulkan Pipeline Layouts
- OpenGL Program Objects
- DirectX-12 Root Signatures
- nativen Handles

---

## 8. Graphics Pipeline Description

Neu:

```
GraphicsPipelineContractDescription
```

Die Description enthält:

```
GraphicsProgramReference
PipelineLayoutDescription
GraphicsShaderModuleDescription[]
GraphicsVertexLayout?
GraphicsPrimitiveTopology
GraphicsRasterizationState
GraphicsDepthStencilState
GraphicsMultisampleState
GraphicsBlendState
GraphicsAttachmentRequirements?
ConfigurationFingerprint
```

## 8.1 Graphics Program Reference

```
ShaderProgramId
CompositionFingerprint
```

Damit referenziert die Pipeline ein konkretes Logical Program und dessen konkrete Artifact-Zusammensetzung.

Sie verwendet keine Shader-Dateipfade.

## 8.2 Graphics Shader Modules

Die Shader Module werden stage-basiert referenziert.

Geprüft wird:

- keine doppelte Stage
- keine Compute Stage innerhalb einer Graphics Pipeline

## 8.3 Graphics States

Backend-neutrale State-Modelle wurden ergänzt für:

### Primitive Topology

```
PointList
LineList
LineStrip
TriangleList
TriangleStrip
TriangleFan
PatchList
```

### Rasterization

```
CullMode
FrontFace
PolygonMode
```

### Depth/Stencil

```
Depth Test
Depth Write
Compare Operation
Stencil Test
```

### Multisampling

```
Sample Count
Alpha-to-Coverage
```

### Blending

```
Blend Enable
Color Factors
Alpha Factors
Color Operation
Alpha Operation
Write Mask
```

### Attachment Requirements

```
Color Formats
Depth Format
Stencil Format
Sample Count
```

Die Attachment-Anforderungen enthalten keine nativen RenderPass- oder Framebuffer-Objekte.

---

## 9. Compute Pipeline Description

Neu:

```
ComputePipelineDescription
```

Compute besitzt eine eigenständige Description und verwendet keine Graphics-spezifischen Pipeline States.

Enthalten sind:

```
GraphicsProgramReference
PipelineLayoutDescription
Compute Shader Module
GraphicsWorkgroupRequirements?
ConfigurationFingerprint
```

Das Shader Module muss `ShaderStage.Compute` besitzen.

Optional können Workgroup Requirements beschreiben:

```
X
Y
Z
Specialization-Abhängigkeit
```

Nicht enthalten sind:

- Dispatch-Größen
- Queues
- Scheduling
- Device Limits
- Command Encoding
- native Compute Pipelines

---

## 10. Graphics-/Compute-Trennung

Gemeinsam verwendet werden:

```
Program Reference
Composition Fingerprint
Pipeline Layout
Shader Module Description
Configuration Fingerprint
```

Graphics-spezifisch bleiben:

```
Vertex Input
Primitive Topology
Tessellation
Rasterization
Depth/Stencil
Multisampling
Blending
Attachments
```

Compute-spezifisch bleiben:

```
Compute Entry Point
Workgroup Requirements
Compute Resource Requirements
```

Es wurde keine einzige übermäßig generische Pipelineklasse mit zahlreichen optionalen Graphics-/Compute-Properties eingeführt.

---

## 11. Integration mit Reflection und Shader Module

TKE.Graphics verwaltet keine Reflection Results und keine Reflection Registry.

Die Architektur bleibt:

```
Shader Module
    Source
    Compilation
    Artifact
    Reflection
    Logical Program
    Variant

TKE.Graphics
    GPU Shader Module Description
    Resource Binding Description
    Resource Layout Description
    Pipeline Layout Description
    Graphics Pipeline Description
    Compute Pipeline Description
```

Die Phase-9-Reflection-Daten können in die neuen Graphics Resource Contracts projiziert werden.

Eine solche Projection soll außerhalb von TKE.Graphics erfolgen, damit:

- TKE.Graphics nicht von `TKingEngine.Modules` abhängig wird
- die Reflection Registry im Shader Module bleibt
- TKE.Graphics nur stabile GPU-relevante Snapshots konsumiert

Eine konkrete Reflection-Projection wurde in dieser Phase nicht implementiert.

---

## 12. Bestehende Übergangsarchitektur

Unverändert erhalten bleiben:

```
GraphicsShaderPipelineDescription
GraphicsBlendedPipelineDescription
ShaderPath-basierte Renderer-Pipeline-Auswahl
IGraphicsBackend.SubmitShaders(CompiledShaderArtifact, ...)
VulkanShaderBinary
VulkanDescriptorManager
VulkanGraphicsPipeline
path-/stage-basierte Vulkan-Resolver
```

Diese Übergangslösungen wurden nicht umfassend migriert.

Insbesondere wurde nicht geändert:

```
TKingEngine.Infrastructure/Graphics/Backend/IGraphicsBackend.cs
TKingEngine.Infrastructure/Graphics/Integration/Vulkan/VulkanContext.cs
TKingEngine.Modules/Renderer/Manager/RendererManager.cs
```

Die neuen Contracts existieren zunächst unabhängig vom alten Runtime-Pfad.

---

## 13. Identity- und Fingerprint-Modell

Getrennt bleiben:

```
ShaderArtifactId
ShaderProgramId
ShaderProgramVariantId
CompositionFingerprint
ShaderReflectionResultId
ResourceLayout Fingerprint
PipelineLayout Fingerprint
Graphics Pipeline Fingerprint
Compute Pipeline Fingerprint
```

## Graphics Pipeline Fingerprint

Berücksichtigt werden:

- Program Identity
- Program Composition Fingerprint
- Pipeline Layout Fingerprint
- Shader Module Artifact IDs
- Shader Stages
- Entry Points
- Artifact Formats
- Primitive Topology
- Rasterization State
- Depth/Stencil State
- Multisampling State
- Blend State
- Attachment Requirements

## Compute Pipeline Fingerprint

Berücksichtigt werden:

- Program Identity
- Program Composition Fingerprint
- Pipeline Layout Fingerprint
- Compute Artifact ID
- Compute Entry Point
- Workgroup Requirements

Nicht berücksichtigt werden:

- Debug Labels
- Registry-Reihenfolge
- native GPU Handles
- Compiler Runtime State
- Zeitstempel

Es wurde keine Pipeline Registry und kein Pipeline Cache implementiert.

---

## 14. Projektgrenzen

Die neuen Contracts befinden sich ausschließlich in:

```
TKingEngine.Graphics
```

TKE.Graphics referenziert weiterhin nur:

```
TKingEngine.Internal
TKingEngine.Mathematics
```

Es wurde keine Abhängigkeit eingeführt zu:

```
TKingEngine.Modules
TKingEngine.Infrastructure
TKingEngine.Root
```

Das Shader Module bleibt Eigentümer von:

- Artifacts
- Programs
- Variants
- Reflection
- Compilation
- Source Processing

Infrastructure bleibt Eigentümer von:

- Vulkan
- nativen Shader Modules
- nativen Pipeline Objects
- Descriptor Allocation
- Backend Translation

Root und Composition wurden nicht um fachliche Logik erweitert.

---

## 15. Tests

Neu erstellt:

```
TKingEngine.Test/Graphics/Shader/GraphicsShaderPipelineContractTests.cs
```

Abgedeckt werden:

- deterministischer Resource Layout Fingerprint
- Reihenfolgeunabhängigkeit
- inkompatible Resource Bindings
- kompatible Stage Visibility
- Push-Constant-Überlappungen
- Graphics Pipeline mit Compute Stage wird abgewiesen
- Compute Pipeline benötigt Compute Stage
- Compute Pipeline besitzt einen eigenen Fingerprint
- Graphics-/Compute-Trennung

---

## 16. Testergebnis

Gesamte Test-Suite:

```
633 Tests erfolgreich
0 Fehler
0 übersprungen
```

Während des Testlaufs erscheint weiterhin die bereits bestehende xUnit-Warnung:

```
xUnit1031
EngineDiagnosticsSinkTests.cs
```

Diese Warnung stammt nicht aus Phase 10.

---

## 17. Build-Ergebnis

Solution-Build:

```
0 Fehler
0 Warnungen
```

Ausgeführt:

```
dotnet build The-King-Engine.sln --no-restore
```

Tests:

```
dotnet test TKingEngine.Test/TKingEngine.Test.csproj --no-restore
```

---

## 18. Dokumentation

Neu erstellt:

```
TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Graphics Pipeline Contracts-Phase.md
```

Dokumentiert werden:

- Shader Module Description
- Resource Binding Contracts
- Resource Layouts
- Pipeline Layouts
- Graphics-/Compute-Trennung
- Pipeline-Fingerprints
- Reflection-Projektionsgrenze
- Abgrenzung zur Vulkan-Übergangsarchitektur

Die bestehende persönliche Datei:

```
TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Rework-Phase.md
```

wurde nicht verändert oder zurückgesetzt.

---

## 19. Bekannte Einschränkungen

1. Die neuen Contracts sind additiv und noch nicht in den bestehenden Renderer-/Vulkan-Pfad migriert.
2. `GraphicsResourceSet` und das bisherige `GraphicsResourceLayout` bleiben Runtime-/Material-Konzepte.
3. Eine konkrete Reflection-Projection vom Shader Module nach TKE.Graphics wurde noch nicht implementiert.
4. `GraphicsShaderModuleDescription` verwendet Stage und Entry Point als immutable Snapshot des referenzierten Artifacts.
5. Eine automatische Prüfung dieses Snapshots gegen die Artifact Registry erfolgt noch nicht innerhalb von TKE.Graphics.
6. Native Pipeline-Erstellung bleibt vollständig in späteren Backend-Phasen.
7. Backend-Capability Validation wurde nicht implementiert.
8. Die bestehenden path-basierten Übergangsverträge bleiben vorerst erhalten.

---

## 20. Geänderte und neue Dateien

### Neue Graphics-Dateien

```
TKingEngine.Graphics/Shader/GraphicsShaderModuleDescription.cs
TKingEngine.Graphics/Shader/Binding/GraphicsResourceBindingDescription.cs
TKingEngine.Graphics/Shader/Binding/GraphicsResourceLayoutDescription.cs
TKingEngine.Graphics/Shader/Pipeline/GraphicsPipelineLayoutDescription.cs
TKingEngine.Graphics/Shader/Pipeline/GraphicsPipelineState.cs
TKingEngine.Graphics/Shader/Pipeline/GraphicsPipelineDescriptionContracts.cs
```

### Neue Test-Datei

```
TKingEngine.Test/Graphics/Shader/GraphicsShaderPipelineContractTests.cs
```

### Neue Dokumentation

```
TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Graphics Pipeline Contracts-Phase.md
```

Bestehende Shader-, Compiler-, Reflection-, Vulkan- und Renderer-Dateien wurden nicht geändert.

---

## 21. Git-Status

Aktueller HEAD bleibt:

```
e06aa25 – Shader Rework Phase 9
```

Keine Commits oder Pushes wurden durchgeführt.

Der Working Tree enthält:

```
M TKingEngine.Documentation/.obsidian/workspace.json
M TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Rework-Phase.md
?? TKingEngine.Documentation/API/Obsidian/Personal/Todo/Shader Graphics Pipeline Contracts-Phase.md
?? TKingEngine.Graphics/Shader/
?? TKingEngine.Test/Graphics/Shader/
```

Die persönliche Roadmap-Datei wurde erhalten und nicht verändert.

---

## 22. Abschlussbewertung

Phase 10 ist im freigegebenen Scope umgesetzt.

TKE.Graphics besitzt nun ein backend-neutrales Fundament für:

```
GraphicsShaderModuleDescription
GraphicsResourceBindingDescription
GraphicsResourceLayoutDescription
PipelineLayoutDescription
GraphicsPipelineContractDescription
ComputePipelineDescription
```

Die Verantwortlichkeitstrennung bleibt erhalten:

```
Shader Module
    Source
    Compilation
    Artifacts
    Programs
    Variants
    Reflection

TKE.Graphics
    GPU Shader Descriptions
    Resource Binding Contracts
    Resource Layouts
    Pipeline Layouts
    Graphics Pipeline Descriptions
    Compute Pipeline Descriptions

Infrastructure
    Native Backend Translation
    Vulkan Objects
    Native Pipeline Creation
```

Die bestehende Vulkan- und Renderer-Übergangsarchitektur wurde bewusst nicht migriert. Phase 10 etabliert zunächst ausschließlich die neutralen GPU-Verträge und deren deterministische Konfigurationen.