using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Shader.Facade;
using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Shader.Loader;
using TKingEngine.Modules.Shader.Manager;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Stage;
using TKingEngine.Modules.Shader.HotReload;
using TKingEngine.Modules.Shader.Source;
using TKingEngine.Modules.Shader.Compilation;
using TKingEngine.Modules.Shader.Program;
using TKingEngine.Modules.Shader.Variant;
using TKingEngine.Modules.Shader.Reflection;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Core.Threading;
using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Source;
using TKingEngine.Internal.Shader.Reflection;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Owns the current shader-domain entry points used by the engine.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The module currently exposes shader binaries through the existing graphics runtime path.
    ///         This coupling is transitional and will be separated in a later migration phase.
    ///     </para>
    ///     <para>
    ///         Shader hot reload is owned by the Shader Module. Asset access and the existing
    ///         graphics invalidation bridge are injected dependencies; Assets does not own the
    ///         shader reload lifecycle.
    ///     </para>
    ///
    ///     <para>
    ///     </para>
    ///
    ///     <para>
    ///         The lifecycle proceeds through the module phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Build"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Config"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Wire"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Validate"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Activate"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Runtime"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref=""/>
    ///     </para>
    /// </remarks>
    internal sealed class ShaderModule : IModule
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for assets subsystem lifecycle diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        private readonly        IShaderCompiler _compiler;
        private readonly        IShaderReflector _reflector;
        private IAssetLoader? _assetLoader;
        private ShaderHotReloadCoordinator? _hotReload;
        private ShaderDependencyIndex? _dependencyIndex;
        private ShaderReloadGenerationStore? _reloadGenerations;
        private ShaderRuntimeStateStore? _runtimeState;
        private ShaderProgramDefinitionRegistry? _programDefinitions;
        private ShaderProgramVariantDefinitionRegistry? _variantDefinitions;
        /// <summary>📦 <i>Logging category assigned to the input module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifying this assets module.</i></summary>
        private static readonly string      LogContext  = nameof(ShaderModule);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "Shader";

        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IShaderManager Manager { get; private set; } = null!;
        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IShaderRegistry Registry { get; private set; } = null!;
        public IShaderProgramRegistry ProgramRegistry { get; private set; } = null!;
        public ShaderProgramComposer ProgramComposer { get; private set; } = null!;
        public IShaderVariantRegistry VariantRegistry { get; private set; } = null!;
        public ShaderProgramVariantRegistry ProgramVariantRegistry { get; private set; } = null!;
        public ShaderProgramVariantComposer ProgramVariantComposer { get; private set; } = null!;
        internal ShaderProgramDefinitionRegistry ProgramDefinitions => _programDefinitions
            ?? throw new InvalidOperationException("Shader program definitions are not initialized.");
        internal ShaderProgramVariantDefinitionRegistry VariantDefinitions => _variantDefinitions
            ?? throw new InvalidOperationException("Shader variant definitions are not initialized.");
        public IShaderReflectionRegistry ReflectionRegistry { get; private set; } = null!;
        public IShaderReflectionService ReflectionService { get; private set; } = null!;
        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IShaderLoader Loader { get; private set; } = null!;
        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public ShaderFacade Facade { get; private set; } = null!;

        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public ShaderFacade Shader => Facade;

        internal void AttachWorkerRuntime(WorkerPool workerPool, Func<Action, bool> postGameAction)
        {
            ArgumentNullException.ThrowIfNull(workerPool);
            ArgumentNullException.ThrowIfNull(postGameAction);
            (_hotReload ?? throw new InvalidOperationException("Shader hot reload is not wired."))
                .AttachWorkerPool(workerPool, postGameAction);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public ShaderModule(ILogger logger, IShaderCompiler compiler, IShaderReflector reflector)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(compiler);
            ArgumentNullException.ThrowIfNull(reflector);

            this._logger = logger;
            this._compiler = compiler;
            this._reflector = reflector;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🏗️ Constructs the platform-agnostic shader processing stack.
        ///
        ///     <para>
        ///     </para>
        ///
        ///     <para>
        ///     </para>
        /// </remarks>
        public void Build()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            Manager  = new ShaderManager();
            Registry = new ShaderRegistry(Manager);
            _dependencyIndex = new ShaderDependencyIndex();
            _reloadGenerations = new ShaderReloadGenerationStore();
            _runtimeState = new ShaderRuntimeStateStore();
            _programDefinitions = new ShaderProgramDefinitionRegistry();
            _variantDefinitions = new ShaderProgramVariantDefinitionRegistry();
            ReflectionRegistry = new ShaderReflectionRegistry();
            ReflectionService = new ShaderReflectionService(
                new[] { _reflector }, ReflectionRegistry);
            ProgramRegistry = new ShaderProgramRegistry();
            IShaderProgramInterfaceValidator interfaceValidator =
                new ShaderProgramInterfaceValidator(Registry, ReflectionRegistry);
            ProgramComposer = new ShaderProgramComposer(
                Registry,
                ProgramRegistry,
                interfaceValidator,
                _runtimeState,
                _programDefinitions);
            VariantRegistry = new ShaderVariantRegistry();
            ProgramVariantRegistry = new ShaderProgramVariantRegistry();
            ProgramVariantComposer = new ShaderProgramVariantComposer(
                ProgramRegistry, VariantRegistry, Registry, ProgramVariantRegistry, interfaceValidator, _runtimeState,
                _variantDefinitions);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public void Config()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Config skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///     </para>
        /// </remarks>
        /// <param name="context">🧩 <i></i></param>
        /// <param name="services">🧷 <i>Shared service container used to resolve the assets backend service factory.</i></param>
        public void Wire(
            IModuleContext context,
            IServiceContext services
            )
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);

            _logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            AssetsModule assetsModule = context.Get<AssetsModule>();
            _assetLoader = assetsModule.Loader;
            
            Loader = new ShaderLoader(
                _logger,
                assetsModule.Loader,
                Registry,
                new ShaderStageResolver(),
                new ShaderSourceProcessingService(
                    new ShaderSourceResolver(assetsModule.Loader),
                    new ShaderSourceProcessorRegistry(
                        new IShaderSourceProcessor[] { new GlslShaderSourceProcessor() })),
                 new ShaderCompilationService(
                     new ShaderCompilationRequestValidator(),
                     new ShaderCompilerResolver(
                         new ShaderCompilerRegistry(new[] { _compiler }))),
                  _dependencyIndex
              );

            Facade = new ShaderFacade(
                Loader,
                Registry,
                ProgramRegistry,
                ProgramComposer,
                VariantRegistry,
                ProgramVariantRegistry,
                ProgramVariantComposer,
                _runtimeState!);

            _hotReload = new ShaderHotReloadCoordinator(
                _logger,
                assetsModule.Loader,
                Loader,
                context.Get<GraphicsModule>().Manager,
                services.Get<IEngineThreadingContext>().CancellationToken,
                _dependencyIndex,
                _reloadGenerations);
            _hotReload.AttachRuntimeState(
                _runtimeState!,
                (path, stage) => Registry.Require(path, stage).Id,
                RecomposeChangedDefinitions);
        }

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

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// </exception>
        public void Validate()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Validate shader module"
            );

            if (Manager is null)
                throw new InvalidOperationException(
                    "Shader manager is not initialized."
            );

            if (Registry is null)
                throw new InvalidOperationException(
                    "Shader registry is not initialized."
            );

            if (ProgramRegistry is null || ProgramComposer is null
                || VariantRegistry is null || ProgramVariantRegistry is null || ProgramVariantComposer is null
                || ReflectionRegistry is null || ReflectionService is null)
                throw new InvalidOperationException(
                    "Shader program management is not initialized."
            );

            if (Loader is null)
                throw new InvalidOperationException(
                    "Shader loader is not initialized."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public void Activate()
        {
            if (_hotReload is null)
                throw new InvalidOperationException("Shader hot-reload coordinator is not initialized.");

            IAssetLoader assetLoader = _assetLoader
                ?? throw new InvalidOperationException("Asset loader is not wired.");

            foreach (string root in assetLoader.GetMountRoots(AssetLoader.EngineMountId))
                _hotReload.Watch(root);
            foreach (string root in assetLoader.GetMountRoots(AssetLoader.GameMountId))
                _hotReload.Watch(root);

            _logger.Debug(
                LogCategory,
                LogContext,
                "Activate skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///     </para>
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry provided by the engine orchestrator.</i></param>
        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            _logger.Debug(
                LogCategory,
                LogContext,
                "Runtime skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public void Shutdown()
        {
            _hotReload?.StopAll();
        }

        public void Dispose()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            _hotReload?.Dispose();
            _hotReload = null;
            _reloadGenerations?.Dispose();
            _reloadGenerations = null;
            _runtimeState?.Dispose();
            _runtimeState = null;
            _dependencyIndex = null;
            Registry?.Clear();
            ProgramRegistry?.Clear();
            VariantRegistry?.Clear();
            ProgramVariantRegistry?.Clear();
            ReflectionRegistry?.Clear();
            Manager?.Dispose();

            Manager  = null!;
            Registry = null!;
            ProgramRegistry = null!;
            ProgramComposer = null!;
            VariantRegistry = null!;
            ProgramVariantRegistry = null!;
            ProgramVariantComposer = null!;
            ReflectionRegistry = null!;
            ReflectionService = null!;
            Loader   = null!;
            _assetLoader = null;

            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
