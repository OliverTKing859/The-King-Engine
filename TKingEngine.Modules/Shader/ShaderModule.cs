using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Shader;

using TKingEngine.Core.Module;
using TKingEngine.Core.Module.Lifecycle;
using TKingEngine.Core.Services;

using TKingEngine.Infrastructure.ShaderCompiler.Services;

using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Binary;
using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection;
using TKingEngine.Internal.Shader.Source;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Assets.Contracts;
using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Shader.Compilation.Registry;
using TKingEngine.Modules.Shader.Compilation.Resolver;
using TKingEngine.Modules.Shader.Compilation.Service;
using TKingEngine.Modules.Shader.Compilation.Validator.Request;
using TKingEngine.Modules.Shader.Contracts;
using TKingEngine.Modules.Shader.Facade;
using TKingEngine.Modules.Shader.HotReload;
using TKingEngine.Modules.Shader.Loader;
using TKingEngine.Modules.Shader.Manager;
using TKingEngine.Modules.Shader.Program;
using TKingEngine.Modules.Shader.Reflection;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Source;
using TKingEngine.Modules.Shader.Stage;
using TKingEngine.Modules.Shader.Variant;

namespace TKingEngine.Modules.Shader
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
    ///         ðŸ§± <i>Related classes and interfaces:</i>
        ///         <seealso cref="IShaderBinarySource"/>
        ///         <seealso cref="IShaderContract"/>
    ///     </para>
    /// </remarks>
    internal sealed class ShaderModule : IModule, IBackendServiceRegistrar,
        IShaderContract,
        IShaderBinarySource,
        IAssetTypeContributor
    {
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // FIELDS
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        /// <summary>ðŸ–¨ï¸ <i>Logger used for assets subsystem lifecycle diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        private IShaderCompiler _compiler = null!;
        private IShaderReflector _reflector = null!;
        private IAssetLoader? _assetLoader;
        private IServiceContext? _services;
        private ShaderHotReloadCoordinator? _hotReload;
        private ShaderDependencyIndex? _dependencyIndex;
        private ShaderReloadGenerationStore? _reloadGenerations;
        private ShaderRuntimeStateStore? _runtimeState;
        private ShaderProgramDefinitionRegistry? _programDefinitions;
        private ShaderProgramVariantDefinitionRegistry? _variantDefinitions;
        private ShaderRuntimeRecompositionCoordinator? _recomposition;
        /// <summary>ðŸ“¦ <i>Logging category assigned to the input module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>ðŸ§­ <i>Logging context identifying this assets module.</i></summary>
        private static readonly string      LogContext  = nameof(ShaderModule);

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // PROPERTIES
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        /// <inheritdoc />
        public string Name => "Shader";

        public IReadOnlyCollection<string> Dependencies { get; } = ["Assets"];
        public ModuleDisposalAffinity DisposalAffinity
            => ModuleDisposalAffinity.Platform;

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

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // CONSTRUCTOR
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public ShaderModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this._logger = logger;
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // SERVICE REGISTRATION
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public void RegisterBackendServices(IServiceRegistry services)
            => services.Register<IShaderCompilerServices>(new ShaderCompilerServices());

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // LIFECYCLE
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        /// <inheritdoc />
        /// <remarks>
        ///     ðŸ—ï¸ Constructs the platform-agnostic shader processing stack.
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
                _variantDefinitions
            );
        }

        public void Configure()
        {
            _logger.Debug(LogCategory, LogContext, "Configure skipped; compiler wiring is deferred to Wire");
        }

        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///     </para>
        /// </remarks>
        /// <param name="context">ðŸ§© <i></i></param>
        /// <param name="services">ðŸ§· <i>Shared service container used to resolve the assets backend service factory.</i></param>
        public void Wire(IModuleContext modules, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);

            _logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            IShaderCompilerServices shaderServices = services.Get<IShaderCompilerServices>();
            _compiler = shaderServices.CreateCompiler();
            _reflector = shaderServices.CreateReflector();
            ReflectionService = new ShaderReflectionService(new[] { _reflector }, ReflectionRegistry);

            _services = services;
            IAssetLoader assetLoader = modules.GetContract<IAssetLoader>();
            _assetLoader = assetLoader;

            Loader = new ShaderLoader(
                _logger,
                assetLoader,
                Registry,
                new ShaderStageResolver(),
                new ShaderSourceProcessingService(
                    new ShaderSourceResolver(assetLoader),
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
                _runtimeState!,
                ReflectionService);
            _recomposition = new ShaderRuntimeRecompositionCoordinator(
                ProgramComposer,
                ProgramVariantComposer,
                _programDefinitions!,
                _variantDefinitions!,
                _runtimeState!);

            _hotReload = new ShaderHotReloadCoordinator(
                _logger,
                assetLoader,
                Loader,
                modules.GetContract<IGraphicsPipelineInvalidationSink>(),
                services.Get<IEngineThreadingContext>().CancellationToken,
                _dependencyIndex,
                _reloadGenerations);
            _hotReload.AttachRuntimeState(
                _runtimeState!,
                (path, stage) => Registry.Require(path, stage).Id,
                _recomposition.Recompose,
                result =>
                {
                    _recomposition.Publish(result);
                    Facade.RefreshRuntime(result);
                }
            );
        }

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

        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public void Activate()
        {
            if (_hotReload is null)
                throw new InvalidOperationException("Shader hot-reload coordinator is not initialized.");

            IAssetLoader assetLoader = _assetLoader
                ?? throw new InvalidOperationException("Asset loader is not wired.");

            IServiceContext services = _services
                ?? throw new InvalidOperationException("Shader services are not wired.");
            _hotReload.AttachWorkerRuntime(
                services.Get<IEngineWorkerPool>(),
                services.Get<IEngineGameThreadServices>().PostAction);

            foreach (string root in assetLoader.GetMountRoots(AssetMountIds.Engine))
                _hotReload.Watch(root);
            foreach (string root in assetLoader.GetMountRoots(AssetMountIds.Game))
                _hotReload.Watch(root);

            _logger.Debug(
                LogCategory,
                LogContext,
                "Activate skipped"
            );
        }

        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///     </para>
        /// </remarks>
        /// <param name="registry">ðŸ“š <i>Central runtime registry provided by the engine orchestrator.</i></param>
        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            _logger.Debug(
                LogCategory,
                LogContext,
                "Runtime skipped"
            );
        }

        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public void Shutdown()
        {
            _hotReload?.StopAll();
        }

        public void Disposed()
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
            _services = null;

            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // CONTRACT SURFACE
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        IShader IShaderContract.Shader => Shader;

        public void RegisterAssetTypes(IAssetTypeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            registry.Register<IShader>(path => Loader.Load(path));
        }

        CompiledShaderArtifact IShaderBinarySource.RequireStage(ShaderStage stage)
            => Registry.RequireStage(stage);

        CompiledShaderArtifact IShaderBinarySource.Require(string assetPath, ShaderStage stage)
            => Registry.Require(assetPath, stage);

        bool IShaderBinarySource.TryGetArtifact(ShaderArtifactId id, out CompiledShaderArtifact artifact)
            => Registry.TryGetArtifact(id, out artifact);

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // HELPER METHODS
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        private static IShaderProgramDefinition ReplaceArtifact(IShaderProgramDefinition definition, ShaderStage stage, ShaderArtifactId artifact)
        {
            var references = definition.Artifacts.Select(reference =>
                reference.Stage == stage ? new ShaderProgramArtifactReference(stage, artifact) : reference);
            return definition.Kind == ShaderProgramExecutionKind.Compute
                ? new ComputeShaderProgramArtifactDefinition(definition.Id, references, definition.Label)
                : new GraphicsShaderProgramArtifactDefinition(definition.Id, references, definition.Label);
        }

        private static ShaderProgramVariantArtifactDefinition ReplaceArtifact(ShaderProgramVariantArtifactDefinition definition, ShaderStage stage, ShaderArtifactId artifact)
            => new(definition.Id, definition.Program,
                definition.Assignments.Select(assignment => assignment.Stage == stage
                    ? new ShaderProgramVariantAssignment(stage, assignment.Variant, artifact)
                    : assignment), definition.Label);
    }
}
