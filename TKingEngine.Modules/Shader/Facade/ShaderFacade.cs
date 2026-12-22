using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Binary;
using InternalStage = TKingEngine.Internal.Shader.Stage.ShaderStage;

using TKingEngine.Modules.Shader.Asset;
using TKingEngine.Modules.Shader.HotReload;
using TKingEngine.Modules.Shader.Loader;
using TKingEngine.Modules.Shader.Program;
using TKingEngine.Modules.Shader.Reflection;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Variant;

namespace TKingEngine.Modules.Shader.Facade
{
    internal sealed class ShaderFacade : IShader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ShaderData? _data;
        private readonly IShaderLoader? _loader;
        private readonly IShaderRegistry? _artifacts;
        private readonly IShaderProgramRegistry? _programs;
        private readonly ShaderProgramComposer? _programComposer;
        private readonly IShaderVariantRegistry? _variants;
        private readonly ShaderProgramVariantRegistry? _programVariants;
        private readonly ShaderProgramVariantComposer? _variantComposer;
        private readonly ShaderRuntimeStateStore? _runtimeState;
        private readonly IShaderReflectionService? _reflection;
        private readonly Dictionary<ShaderProgramId, ShaderProgramView> _programViews = new();
        private readonly Dictionary<ShaderProgramVariantId, ShaderProgramVariantView> _variantViews = new();
        private readonly Dictionary<string, ShaderDiagnostics> _diagnostics = new(StringComparer.Ordinal);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string Path
            => RequireData().Path;

        public string EntryPoint
            => RequireData().EntryPoint;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderFacade(ShaderData? data = null)
        {
            this._data = data;
        }

        public ShaderFacade(
            IShaderLoader loader,
            IShaderRegistry artifacts,
            IShaderProgramRegistry programs,
            ShaderProgramComposer programComposer,
            IShaderVariantRegistry variants,
            ShaderProgramVariantRegistry programVariants,
            ShaderProgramVariantComposer variantComposer,
            ShaderRuntimeStateStore runtimeState,
            IShaderReflectionService reflection)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
            _programs = programs ?? throw new ArgumentNullException(nameof(programs));
            _programComposer = programComposer ?? throw new ArgumentNullException(nameof(programComposer));
            _variants = variants ?? throw new ArgumentNullException(nameof(variants));
            _programVariants = programVariants ?? throw new ArgumentNullException(nameof(programVariants));
            _variantComposer = variantComposer ?? throw new ArgumentNullException(nameof(variantComposer));
            _runtimeState = runtimeState ?? throw new ArgumentNullException(nameof(runtimeState));
            _reflection = reflection ?? throw new ArgumentNullException(nameof(reflection));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderRegistrationResult<IShaderProgram> RegisterGraphicsProgram(GraphicsShaderProgramDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (_loader is null) return ShaderRegistrationResult<IShaderProgram>.Failure(Unsupported("ShaderRegistryUnavailable"));
            try
            {
                var sources = new Dictionary<InternalStage, ShaderStageSource>
                {
                    [InternalStage.Vertex] = definition.Vertex,
                    [InternalStage.Fragment] = definition.Fragment
                };
                foreach (ShaderStageSource source in definition.OptionalStages ?? Array.Empty<ShaderStageSource>())
                    sources[ToInternalStage(source)] = source;
                var references = new List<TKingEngine.Internal.Shader.Domain.ShaderProgramArtifactReference>();
                foreach ((InternalStage stage, ShaderStageSource source) in sources)
                {
                    _loader.LoadConfigured(source.Path, source.EntryPoint, ToInternalOptions(definition.Configuration));
                    CompiledShaderArtifact artifact = ((IShaderBinarySource)_artifacts!).Require(source.Path, stage);
                    TKingEngine.Internal.Shader.Reflection.ShaderReflectionResult reflection = _reflection!.Reflect(artifact);
                    if (reflection.Status != TKingEngine.Internal.Shader.Reflection.ShaderReflectionStatus.Succeeded)
                    {
                        return ShaderRegistrationResult<IShaderProgram>.Failure(reflection.Diagnostics.Select(diagnostic =>
                            new ShaderDiagnostic(ShaderDiagnosticSeverity.Error, diagnostic.Code, diagnostic.Message,
                                diagnostic.Stage is InternalStage reflectionStage ? (ShaderStageKind)(int)reflectionStage : null)));
                    }
                    references.Add(new TKingEngine.Internal.Shader.Domain.ShaderProgramArtifactReference(stage, artifact.Id));
                }
                var internalDefinition = new TKingEngine.Internal.Shader.Domain.GraphicsShaderProgramDefinition(
                    new Internal.Shader.Domain.ShaderProgramId(definition.Id.Value), references,
                    definition.Label
                );
                TKingEngine.Internal.Shader.Domain.ShaderProgramCompositionResult result = _programComposer!.Compose(internalDefinition);
                if (!result.Succeeded || result.Program is null)
                {
                    var diagnostics = new ShaderDiagnostics(ToDiagnostics(result.Diagnostics));
                    _diagnostics[definition.Id.Value] = diagnostics;
                    return ShaderRegistrationResult<IShaderProgram>.Failure(diagnostics.Values);
                }
                ShaderProgramView view = CreateProgramView(definition.Id, definition.Label, ShaderProgramKind.Graphics, sources, result.Program.CompositionFingerprint, result.Program.Artifacts);
                return ShaderRegistrationResult<IShaderProgram>.Success(view);
            }
            catch (Exception exception)
            {
                var diagnostics = new[] { new ShaderDiagnostic(ShaderDiagnosticSeverity.Error, exception.GetType().Name, exception.Message) };
                _diagnostics[definition.Id.Value] = new ShaderDiagnostics(diagnostics);
                return ShaderRegistrationResult<IShaderProgram>.Failure(diagnostics);
            }
        }

        public ShaderRegistrationResult<IShaderProgram> RegisterComputeProgram(ComputeShaderProgramDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            return ShaderRegistrationResult<IShaderProgram>.Failure(new[]
            {
                new ShaderDiagnostic(
                    ShaderDiagnosticSeverity.Error,
                    "ComputeRuntimeUnavailable",
                    "Compute shader compilation and dispatch are not supported by the active runtime.",
                    ShaderStageKind.Compute
                )
            });
        }

        public bool TryGetProgram(ShaderProgramId id, out IShaderProgram program)
        {
            if (_programViews.TryGetValue(id, out ShaderProgramView? existing))
            {
                program = existing;
                return true;
            }
            if (_runtimeState is not null && _runtimeState.TryGetActiveProgram(new TKingEngine.Internal.Shader.Domain.ShaderProgramId(id.Value), out TKingEngine.Internal.Shader.Domain.IShaderProgram active, out _))
            {
                program = CreateProgramView(id, null,
                    active.Kind == TKingEngine.Internal.Shader.Domain.ShaderProgramKind.Compute
                        ? ShaderProgramKind.Compute : ShaderProgramKind.Graphics,
                    new Dictionary<InternalStage, ShaderStageSource>());
                return true;
            }
            program = null!;
            return false;
        }

        public ShaderRegistrationResult<IShaderProgramVariant> RegisterVariant(ShaderProgramVariantDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (_loader is null || _programComposer is null || _variantComposer is null)
                return ShaderRegistrationResult<IShaderProgramVariant>.Failure(Unsupported("ShaderRegistryUnavailable"));
            try
            {
                if (!TryGetProgram(definition.ProgramId, out IShaderProgram program))
                    return ShaderRegistrationResult<IShaderProgramVariant>.Failure(new[] { new ShaderDiagnostic(ShaderDiagnosticSeverity.Error, "ProgramNotFound", $"Program '{definition.ProgramId}' was not registered.") });
                var assignments = new List<TKingEngine.Internal.Shader.Domain.ShaderProgramVariantAssignment>();
                var artifactIds = new Dictionary<ShaderStageKind, string>();
                var config = new TKingEngine.Internal.Shader.Domain.ShaderVariantConfiguration(
                    definition.Configuration.Values.Select(pair => new TKingEngine.Internal.Shader.Domain.ShaderDefine(pair.Key, pair.Value))
                );
                foreach ((ShaderStageKind publicStage, ShaderStageSource source) in program.Stages)
                {
                    InternalStage stage = ToInternalStage(publicStage);
                    var stageVariantId = new TKingEngine.Internal.Shader.Domain.ShaderVariantId($"{definition.VariantId.Value}:{stage}");
                    _loader.LoadVariant(source.Path, stage, source.EntryPoint, stageVariantId, config);
                    CompiledShaderArtifact artifact = ((IShaderBinarySource)_artifacts!).Require(source.Path, stage);
                    _reflection!.Reflect(artifact);
                    artifactIds[publicStage] = artifact.Id.Value;
                    TKingEngine.Internal.Shader.Domain.ShaderVariant variant = new(stageVariantId,
                        TKingEngine.Internal.Shader.Domain.ShaderVariantTarget.ForSourceAsset(new TKingEngine.Internal.Shader.Domain.ShaderSourceAssetId(source.Path)),
                        config
                    );
                    _variants!.Publish(variant);
                    assignments.Add(new TKingEngine.Internal.Shader.Domain.ShaderProgramVariantAssignment(stage, stageVariantId, artifact.Id));
                }
                var internalDefinition = new TKingEngine.Internal.Shader.Domain.ShaderProgramVariantDefinition(
                    new TKingEngine.Internal.Shader.Domain.ShaderProgramVariantId(definition.VariantId.Value),
                    new TKingEngine.Internal.Shader.Domain.ShaderProgramId(definition.ProgramId.Value), assignments, definition.Label
                );
                TKingEngine.Modules.Shader.Variant.ShaderProgramVariantCompositionResult result = _variantComposer.Compose(internalDefinition);
                if (!result.Succeeded || result.Variant is null)
                {
                    var diagnostics = new ShaderDiagnostics(ToDiagnostics(result.Diagnostics));
                    _diagnostics[definition.VariantId.Value] = diagnostics;
                    return ShaderRegistrationResult<IShaderProgramVariant>.Failure(diagnostics.Values);
                }
                var view = new ShaderProgramVariantView(program, definition.VariantId, definition.Configuration, definition.Label, artifactIds, result.Variant.CompositionFingerprint);
                _variantViews[definition.VariantId] = view;
                return ShaderRegistrationResult<IShaderProgramVariant>.Success(view);
            }
            catch (Exception exception)
            {
                var diagnostics = new[] { new ShaderDiagnostic(ShaderDiagnosticSeverity.Error, exception.GetType().Name, exception.Message) };
                _diagnostics[definition.VariantId.Value] = new ShaderDiagnostics(diagnostics);
                return ShaderRegistrationResult<IShaderProgramVariant>.Failure(diagnostics);
            }
        }

        public bool TryGetVariant(ShaderProgramVariantId id, out IShaderProgramVariant variant)
        {
            if (_variantViews.TryGetValue(id, out ShaderProgramVariantView? existing))
            {
                variant = existing;
                return true;
            }
            variant = null!;
            return false;
        }

        public ShaderDiagnostics GetDiagnostics(ShaderResourceId resource)
            => _diagnostics.TryGetValue(resource.Value, out ShaderDiagnostics? diagnostics)
                ? diagnostics : ShaderDiagnostics.Empty;

        internal void RefreshRuntime(ShaderRecompositionResult result)
        {
            foreach ((TKingEngine.Internal.Shader.Domain.ShaderProgramId internalId, _) in result.Programs)
            {
                ShaderProgramId id = new(internalId.Value);
                if (_programViews.TryGetValue(id, out ShaderProgramView? view)
                    && _runtimeState!.TryGetActiveProgram(new TKingEngine.Internal.Shader.Domain.ShaderProgramId(id.Value), out TKingEngine.Internal.Shader.Domain.IShaderProgram active, out _))
                {
                    var artifacts = active.Artifacts.ToDictionary(pair => (ShaderStageKind)(int)pair.Key, pair => pair.Value.Value);
                    view.UpdateRuntime(active.CompositionFingerprint, artifacts);
                }
            }
            foreach ((TKingEngine.Internal.Shader.Domain.ShaderProgramVariantId internalId, _) in result.Variants)
            {
                ShaderProgramVariantId id = new(internalId.Value);
                if (!_variantViews.TryGetValue(id, out ShaderProgramVariantView? view)
                    || !_runtimeState!.TryGetActiveVariant(new TKingEngine.Internal.Shader.Domain.ShaderProgramVariantId(id.Value), out TKingEngine.Internal.Shader.Domain.ShaderProgramVariant active, out _))
                    continue;
                var artifacts = active.Assignments.ToDictionary(
                    assignment => (ShaderStageKind)(int)assignment.Stage,
                    assignment => assignment.Artifact.Value
                );
                view.UpdateRuntime(active.CompositionFingerprint, artifacts);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private ShaderProgramView CreateProgramView(ShaderProgramId id, string? label, ShaderProgramKind kind, IReadOnlyDictionary<InternalStage, ShaderStageSource> sources, string? fingerprint = null, IReadOnlyDictionary<InternalStage, TKingEngine.Internal.Shader.Domain.ShaderArtifactId>? artifactIds = null)
        {
            var publicStages = sources.ToDictionary(pair => ToPublicStage(pair.Key), pair => pair.Value);
            var publicArtifacts = artifactIds?.ToDictionary(pair => ToPublicStage(pair.Key), pair => pair.Value.Value);
            if (_programViews.TryGetValue(id, out ShaderProgramView? existing)) return existing;
            var view = new ShaderProgramView(id, kind, label, publicStages, fingerprint, publicArtifacts);
            _programViews[id] = view;
            return view;
        }

        private static InternalStage ToInternalStage(ShaderStageKind stage)
            => stage switch
            {
                ShaderStageKind.Fragment => InternalStage.Fragment,
                ShaderStageKind.Geometry => InternalStage.Geometry,
                ShaderStageKind.TessellationControl => InternalStage.TessellationControl,
                ShaderStageKind.TessellationEvaluation => InternalStage.TessellationEvaluation,
                ShaderStageKind.Compute => InternalStage.Compute,
                _ => InternalStage.Vertex
            };

        private static InternalStage ToInternalStage(ShaderStageSource source)
            => System.IO.Path.GetExtension(source.Path).ToLowerInvariant() switch
            {
                ".frag" => InternalStage.Fragment,
                ".geom" => InternalStage.Geometry,
                ".tesc" => InternalStage.TessellationControl,
                ".tese" => InternalStage.TessellationEvaluation,
                ".comp" => InternalStage.Compute,
                _ => InternalStage.Vertex
            };

        private static TKingEngine.Internal.Shader.Domain.ShaderCompilationOptions? ToInternalOptions(
            TKingEngine.API.Module.Shader.ShaderCompilationConfiguration? configuration)
            => configuration is null ? null : new TKingEngine.Internal.Shader.Domain.ShaderCompilationOptions(
                (TKingEngine.Internal.Shader.Domain.ShaderOptimizationLevel)(int)configuration.Optimization,
                configuration.GenerateDebugInfo,
                configuration.WarningsAsErrors,
                configuration.Defines
            );

        private static ShaderStageKind ToPublicStage(InternalStage stage) => (ShaderStageKind)(int)stage;
        private static IReadOnlyList<ShaderDiagnostic> Unsupported(string code)
            => new[] { new ShaderDiagnostic(ShaderDiagnosticSeverity.Error, code, "The shader runtime is not initialized.") };

        private static IReadOnlyList<ShaderDiagnostic> ToDiagnostics(IEnumerable<TKingEngine.Internal.Shader.Domain.ShaderProgramDiagnostic> diagnostics)
            => diagnostics.Select(diagnostic => new ShaderDiagnostic(
                diagnostic.Severity == TKingEngine.Internal.Shader.Domain.ShaderProgramDiagnosticSeverity.Warning ? ShaderDiagnosticSeverity.Warning : ShaderDiagnosticSeverity.Error,
                diagnostic.Code, diagnostic.Message,
                diagnostic.Stage is InternalStage stage ? (ShaderStageKind)(int)stage : null)).ToArray();

        private static IReadOnlyList<ShaderDiagnostic> ToDiagnostics(IEnumerable<TKingEngine.Modules.Shader.Variant.ShaderProgramVariantDiagnostic> diagnostics)
            => diagnostics.Select(diagnostic => new ShaderDiagnostic(ShaderDiagnosticSeverity.Error, diagnostic.Code, diagnostic.Message)).ToArray();

        private ShaderData RequireData()
            => _data ?? throw new InvalidOperationException("This shader facade is not bound to a shader resource.");
    }
}
