using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Binary;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.Results;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Asset;
using TKingEngine.Modules.Shader.Facade.View.Runtime;
using TKingEngine.Modules.Shader.Facade.View.Variant;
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
        private readonly ShaderData?                                                  _data;
        private readonly IShaderLoader?                                               _loader;
        private readonly IShaderRegistry?                                             _artifacts;
        private readonly IShaderProgramRegistry?                                      _programs;
        private readonly ShaderProgramComposer?                                       _programComposer;
        private readonly IShaderVariantRegistry?                                      _variants;
        private readonly ShaderProgramVariantRegistry?                                _programVariants;
        private readonly ShaderProgramVariantComposer?                                _variantComposer;
        private readonly ShaderRuntimeStateStore?                                     _runtimeState;
        private readonly IShaderReflectionService?                                    _reflection;
        private readonly Dictionary<ShaderProgramId, ShaderProgramView>               _programViews = new();
        private readonly Dictionary<ShaderProgramVariantId, ShaderProgramVariantView> _variantViews = new();
        private readonly Dictionary<string, ShaderDiagnostics>                        _diagnostics  = new(StringComparer.Ordinal);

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
            IShaderLoader                loader,
            IShaderRegistry              artifacts,
            IShaderProgramRegistry       programs,
            ShaderProgramComposer        programComposer,
            IShaderVariantRegistry       variants,
            ShaderProgramVariantRegistry programVariants,
            ShaderProgramVariantComposer variantComposer,
            ShaderRuntimeStateStore      runtimeState,
            IShaderReflectionService     reflection
            )
        {
            _loader          = loader          ?? throw new ArgumentNullException(nameof(loader));
            _artifacts       = artifacts       ?? throw new ArgumentNullException(nameof(artifacts));
            _programs        = programs        ?? throw new ArgumentNullException(nameof(programs));
            _programComposer = programComposer ?? throw new ArgumentNullException(nameof(programComposer));
            _variants        = variants        ?? throw new ArgumentNullException(nameof(variants));
            _programVariants = programVariants ?? throw new ArgumentNullException(nameof(programVariants));
            _variantComposer = variantComposer ?? throw new ArgumentNullException(nameof(variantComposer));
            _runtimeState    = runtimeState    ?? throw new ArgumentNullException(nameof(runtimeState));
            _reflection      = reflection      ?? throw new ArgumentNullException(nameof(reflection));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderRegistrationResult<IShaderProgram> RegisterGraphicsProgram(GraphicsShaderProgramDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (_loader is null)
                return ShaderRegistrationResult<IShaderProgram>.Failure(Unsupported("ShaderRegistryUnavailable"));

            try
            {
                var sources = new Dictionary<ShaderStage, ShaderStageSource>
                {
                    [ShaderStage.Vertex] = definition.Vertex,
                    [ShaderStage.Fragment] = definition.Fragment
                };
                foreach (ShaderStageSource source in definition.OptionalStages ?? Array.Empty<ShaderStageSource>())
                    sources[ToInternalStage(source)] = source;

                var references = new List<ShaderProgramArtifactReference>();
                foreach ((ShaderStage stage, ShaderStageSource source) in sources)
                {
                    _loader.LoadConfigured(
                        source.Path,
                        source.EntryPoint,
                        ToInternalOptions(definition.Configuration)
                        );

                    CompiledShaderArtifact artifact   = ((IShaderBinarySource)_artifacts!).Require(source.Path, stage);
                    ShaderReflectionResult reflection = _reflection!.Reflect(artifact);

                    if (reflection.Status != ShaderReflectionStatus.Succeeded)
                    {
                        return ShaderRegistrationResult<IShaderProgram>.Failure(
                            reflection.Diagnostics.Select(
                                diagnostic => new ShaderDiagnostic(
                                    ShaderDiagnosticSeverity.Error,
                                    diagnostic.Code,
                                    diagnostic.Message,
                                    diagnostic.Stage is ShaderStage reflectionStage ? (ShaderStageKind)(int)reflectionStage : null
                                    )
                                )
                            );
                    }

                    references.Add(new ShaderProgramArtifactReference(stage, artifact.Id));
                }

                var internalDefinition = new GraphicsShaderProgramArtifactDefinition(
                    new ShaderProgramDomainId(definition.Id.Value),
                    references,
                    definition.Label
                    );

                ShaderProgramCompositionResult result = _programComposer!.Compose(internalDefinition);
                if (!result.Succeeded || result.Program is null)
                {
                    var diagnostics = new ShaderDiagnostics(ToDiagnostics(result.Diagnostics));
                    _diagnostics[definition.Id.Value] = diagnostics;

                    return ShaderRegistrationResult<IShaderProgram>.Failure(diagnostics.Values);
                }

                ShaderProgramView view = CreateProgramView(
                    definition.Id,
                    definition.Label,
                    ShaderProgramKind.Graphics,
                    sources,
                    result.Program.CompositionFingerprint,
                    result.Program.Artifacts
                    );

                return ShaderRegistrationResult<IShaderProgram>.Success(view);
            }

            catch (Exception exception)
            {
                var diagnostics = new[] { new ShaderDiagnostic(
                    ShaderDiagnosticSeverity.Error,
                    exception.GetType().Name,
                    exception.Message
                    )
                };

                _diagnostics[definition.Id.Value] = new ShaderDiagnostics(diagnostics);

                return ShaderRegistrationResult<IShaderProgram>.Failure(diagnostics);
            }
        }

        public ShaderRegistrationResult<IShaderProgram> RegisterComputeProgram(ComputeShaderProgramDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);

            return ShaderRegistrationResult<IShaderProgram>.Failure(
                new[]
                {
                    new ShaderDiagnostic(
                        ShaderDiagnosticSeverity.Error,
                        "ComputeRuntimeUnavailable",
                        "Compute shader compilation and dispatch are not supported by the active runtime.",
                        ShaderStageKind.Compute
                        )
                }
                );
        }

        public bool TryGetProgram(ShaderProgramId id, out IShaderProgram program)
        {
            if (_programViews.TryGetValue(id, out ShaderProgramView? existing))
            {
                program = existing;

                return true;
            }

            if (_runtimeState is not null && _runtimeState.TryGetActiveProgram(
                new ShaderProgramDomainId(id.Value),
                out IComposedShaderProgram active,
                out _
                ))
            {
                program = CreateProgramView(id, null,
                    active.Kind == ShaderProgramExecutionKind.Compute
                        ? ShaderProgramKind.Compute : ShaderProgramKind.Graphics,
                    new Dictionary<ShaderStage, ShaderStageSource>()
                );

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
                    return ShaderRegistrationResult<IShaderProgramVariant>.Failure(
                        new[] {
                            new ShaderDiagnostic(
                                ShaderDiagnosticSeverity.Error,
                                "ProgramNotFound",
                                $"Program '{definition.ProgramId}' was not registered."
                                )
                            }
                        );

                var assignments = new List<ShaderProgramVariantAssignment>();
                var artifactIds = new Dictionary<ShaderStageKind, string>();
                var config      = new ShaderVariantDefineSet(definition.Configuration.Values.Select(pair => new ShaderDefine(pair.Key, pair.Value)));

                foreach ((ShaderStageKind publicStage, ShaderStageSource source) in program.Stages)
                {
                    ShaderStage stage = ToInternalStage(publicStage);

                    var stageVariantId = new ShaderVariantId($"{definition.VariantId.Value}:{stage}");

                    _loader.LoadVariant(
                        source.Path,
                        stage,
                        source.EntryPoint,
                        stageVariantId,
                        config
                        );

                    CompiledShaderArtifact artifact = ((IShaderBinarySource)_artifacts!).Require(source.Path, stage);
                    _reflection!.Reflect(artifact);
                    artifactIds[publicStage] = artifact.Id.Value;

                    ShaderVariant variant = new(
                        stageVariantId,
                        ShaderVariantTarget.ForSourceAsset(new ShaderSourceAssetId(source.Path)),
                        config
                        );
                    _variants!.Publish(variant);

                    assignments.Add(
                        new ShaderProgramVariantAssignment(
                            stage,
                            stageVariantId,
                            artifact.Id
                            )
                        );
                }

                var internalDefinition = new ShaderProgramVariantArtifactDefinition(
                    new ShaderProgramVariantDomainId(definition.VariantId.Value),
                    new ShaderProgramDomainId(definition.ProgramId.Value), assignments, definition.Label
                    );

                ShaderProgramVariantCompositionResult result = _variantComposer.Compose(internalDefinition);
                if (!result.Succeeded || result.Variant is null)
                {
                    var diagnostics = new ShaderDiagnostics(ToDiagnostics(result.Diagnostics));
                    _diagnostics[definition.VariantId.Value] = diagnostics;

                    return ShaderRegistrationResult<IShaderProgramVariant>.Failure(diagnostics.Values);
                }

                var view = new ShaderProgramVariantView(
                    program,
                    definition.VariantId,
                    definition.Configuration,
                    definition.Label,
                    artifactIds,
                    result.Variant.CompositionFingerprint
                    );

                _variantViews[definition.VariantId] = view;

                return ShaderRegistrationResult<IShaderProgramVariant>.Success(view);
            }

            catch (Exception exception)
            {
                var diagnostics = new[] { new ShaderDiagnostic(
                    ShaderDiagnosticSeverity.Error,
                    exception.GetType().Name,
                    exception.Message
                    )
                };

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
            foreach ((ShaderProgramDomainId internalId, _) in result.Programs)
            {
                ShaderProgramId id = new(internalId.Value);
                if (_programViews.TryGetValue(id, out ShaderProgramView? view)
                    && _runtimeState!.TryGetActiveProgram(
                        new ShaderProgramDomainId(id.Value),
                        out IComposedShaderProgram active,
                        out _
                        )
                    )
                {
                    var artifacts = active.Artifacts.ToDictionary(pair => (ShaderStageKind)(int)pair.Key, pair => pair.Value.Value);
                    view.UpdateRuntime(active.CompositionFingerprint, artifacts);
                }
            }
            foreach ((ShaderProgramVariantDomainId internalId, _) in result.Variants)
            {
                ShaderProgramVariantId id = new(internalId.Value);
                if (!_variantViews.TryGetValue(id, out ShaderProgramVariantView? view)
                    || !_runtimeState!.TryGetActiveVariant(
                        new ShaderProgramVariantDomainId(id.Value),
                        out ShaderProgramVariant active,
                        out _
                        )
                    )

                    continue;

                var artifacts  =  active.Assignments.ToDictionary(
                    assignment => (ShaderStageKind)(int)assignment.Stage,
                    assignment => assignment.Artifact.Value
                    );

                view.UpdateRuntime(active.CompositionFingerprint, artifacts);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private ShaderProgramView CreateProgramView(
            ShaderProgramId    id,
            string?            label,
            ShaderProgramKind  kind,
            IReadOnlyDictionary<ShaderStage,
            ShaderStageSource> sources,
            string?            fingerprint = null,
            IReadOnlyDictionary<ShaderStage,
            ShaderArtifactId>? artifactIds = null
            )
        {
            var publicStages = sources.ToDictionary(pair => ToPublicStage(pair.Key), pair => pair.Value);
            var publicArtifacts = artifactIds?.ToDictionary(pair => ToPublicStage(pair.Key), pair => pair.Value.Value);
            if (_programViews.TryGetValue(id, out ShaderProgramView? existing))
                return existing;

            var view = new ShaderProgramView(
                id,
                kind,
                label,
                publicStages,
                fingerprint,
                publicArtifacts
                );
            _programViews[id] = view;

            return view;
        }

        private static ShaderStage ToInternalStage(ShaderStageKind stage)
            => stage switch
            {
                ShaderStageKind.Fragment => ShaderStage.Fragment,
                ShaderStageKind.Geometry => ShaderStage.Geometry,
                ShaderStageKind.TessellationControl => ShaderStage.TessellationControl,
                ShaderStageKind.TessellationEvaluation => ShaderStage.TessellationEvaluation,
                ShaderStageKind.Compute => ShaderStage.Compute,
                _ => ShaderStage.Vertex
            };

        private static ShaderStage ToInternalStage(ShaderStageSource source)
            => System.IO.Path.GetExtension(source.Path).ToLowerInvariant() switch
            {
                ".frag" => ShaderStage.Fragment,
                ".geom" => ShaderStage.Geometry,
                ".tesc" => ShaderStage.TessellationControl,
                ".tese" => ShaderStage.TessellationEvaluation,
                ".comp" => ShaderStage.Compute,
                _ => ShaderStage.Vertex
            };

        private static ShaderCompilationOptions? ToInternalOptions(
            ShaderCompilationConfiguration? configuration
            )
            => configuration is null ? null : new ShaderCompilationOptions(
                (ShaderCompilationOptimizationLevel)(int)configuration.Optimization,
                configuration.GenerateDebugInfo,
                configuration.WarningsAsErrors,
                configuration.Defines
                );

        private static ShaderStageKind ToPublicStage(ShaderStage stage) => (ShaderStageKind)(int)stage;
        private static IReadOnlyList<ShaderDiagnostic> Unsupported(string code)
            => new[] { new ShaderDiagnostic(
                ShaderDiagnosticSeverity.Error,
                code,
                "The shader runtime is not initialized."
                )
            };

        private static IReadOnlyList<ShaderDiagnostic> ToDiagnostics(IEnumerable<ShaderProgramDiagnostic> diagnostics)
            => diagnostics.Select(
                diagnostic => new ShaderDiagnostic(
                    diagnostic.Severity == ShaderProgramDiagnosticSeverity.Warning ? ShaderDiagnosticSeverity.Warning : ShaderDiagnosticSeverity.Error,
                    diagnostic.Code, diagnostic.Message,
                    diagnostic.Stage is ShaderStage stage ? (ShaderStageKind)(int)stage : null
                    )
                ).ToArray();

        private static IReadOnlyList<ShaderDiagnostic> ToDiagnostics(IEnumerable<ShaderProgramVariantDiagnostic> diagnostics)
            => diagnostics.Select(
                diagnostic => new ShaderDiagnostic(
                    ShaderDiagnosticSeverity.Error,
                    diagnostic.Code,
                    diagnostic.Message
                    )
                ).ToArray();

        private ShaderData RequireData()
            => _data ?? throw new InvalidOperationException(
                "This shader facade is not bound to a shader resource."
                );
    }
}
