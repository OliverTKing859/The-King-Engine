using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Texture;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Internal.Core.Threading;

using TKingEngine.Modules.Assets.Facade;
using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Assets.Manager;
using TKingEngine.Modules.Assets.Registry;
using TKingEngine.Modules.Texture.Loader;

using TKingEngine.Root.Engine.Shader.HotReload;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    /// </summary>
    /// <remarks>
    ///     <para>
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
    internal sealed class AssetsModule : IModule
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for assets subsystem lifecycle diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category assigned to the input module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifying this assets module.</i></summary>
        private static readonly string      LogContext  = nameof(AssetsModule);
        /// <summary>Hot-reload coordinator; null when the shader module is absent.</summary>
        private ShaderHotReloadCoordinator? _coordinator;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "Assets";

        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IAssetLoader       Loader { get; private set; } = null!;
        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IAssetManager      Manager { get; private set; } = null!;
        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IAssetTypeRegistry Registry { get; private set; } = null!;
        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public AssetsFacade       Facade { get; private set; } = null!;

        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IAssets Assets => Facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="AssetsModule"/> class
        ///     with the primary engine logging service.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared engine logger used for assets subsystem lifecycle tracking.</i></param>
        public AssetsModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🏗️ Constructs the platform-agnostic assets processing stack.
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

            var assetLoader = new AssetLoader(_logger);

            // Discover the engine asset root from the application binary's directory hierarchy.
            // Engine assets are packaged in an 'engine-assets/' directory alongside the binary.
            string? engineRoot = DiscoverEngineAssetRoot();
            if (engineRoot is not null)
            {
                assetLoader.RegisterMount(AssetLoader.EngineMountId, engineRoot);
                _logger.Info(LogCategory, LogContext, $"Engine asset root registered: '{engineRoot}'.");
            }
            else
            {
                assetLoader.RegisterMount(AssetLoader.EngineMountId);
                _logger.Warn(LogCategory, LogContext,
                    "Engine asset root 'engine-assets/' was not found near the application binary. " +
                    "Engine-owned assets will not be available until it is present.");
            }

            Loader   = assetLoader;
            Manager  = new AssetManager();
            Registry = new AssetTypeRegistry();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ENGINE ASSET ROOT DISCOVERY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Walks up from <see cref="AppContext.BaseDirectory"/> looking for the
        ///     engine-owned <c>engine-assets/</c> directory that is packaged alongside
        ///     the application binary by <c>TKingEngine.Root.csproj</c>.
        /// </summary>
        private static string? DiscoverEngineAssetRoot()
        {
            DirectoryInfo? current = new(AppContext.BaseDirectory);

            while (current is not null)
            {
                string candidate = Path.Combine(current.FullName, "engine-assets");
                if (Directory.Exists(candidate))
                    return candidate;

                current = current.Parent;
            }

            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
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
            IModuleContext  context,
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

            var textureModule = context.Get<TextureModule>();

            if (context.TryGet<ShaderModule>(out var shaderModule))
            {
                Registry.Register(path => shaderModule!.Loader.Load(path));

                // Create the hot-reload coordinator so shader source changes at runtime
                // trigger recompilation and pipeline invalidation without requiring a restart.
                _coordinator = new ShaderHotReloadCoordinator(
                    _logger,
                    Loader,
                    shaderModule.Loader,
                    context.Get<GraphicsModule>().Manager,
                    services.Get<IEngineThreadingContext>().CancellationToken);
            }
            Registry.Register<ITexture>(new TextureLoader(
                _logger,
                Loader,
                textureModule.Manager,
                () => textureModule.ImageService
                    ?? throw new InvalidOperationException("The image service is not active.")
            ).Load);

            Facade = new AssetsFacade(Registry);
        }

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
                "Validate assets module"
            );

            if (Loader is null)
                throw new InvalidOperationException(
                    "Asset loader is not initialized."
            );

            if (Assets is null)
                throw new InvalidOperationException(
                    "Assets facade is not initialized."
            );

            if (Manager is null)
                throw new InvalidOperationException(
                    "Asset runtime manager blueprint is not initialized."
            );

            if (Registry is null)
                throw new InvalidOperationException(
                    "Asset type registry is not initialized."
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
            // Start watching all registered engine and game asset roots for shader changes.
            if (_coordinator is not null)
            {
                foreach (string root in Loader.GetMountRoots(AssetLoader.EngineMountId))
                    _coordinator.Watch(root);
                foreach (string root in Loader.GetMountRoots(AssetLoader.GameMountId))
                    _coordinator.Watch(root);

                _logger.Info(LogCategory, LogContext, "Shader hot-reload watchers started.");
            }
            else
            {
                _logger.Debug(LogCategory, LogContext, "Activate skipped");
            }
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
            _coordinator?.StopAll();
        }

        public void Dispose()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            _coordinator?.Dispose();
            _coordinator = null;

            Facade   = null!;
            Manager  = null!;
            Registry = null!;
            Loader   = null!;

            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
