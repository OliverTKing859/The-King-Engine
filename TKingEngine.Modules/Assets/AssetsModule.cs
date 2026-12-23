using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Assets;

using TKingEngine.Internal.Assets;

using TKingEngine.Core.Module;
using TKingEngine.Core.Module.Lifecycle;
using TKingEngine.Core.Services;

using TKingEngine.Modules.Assets.Contracts;
using TKingEngine.Modules.Assets.Facade;
using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Assets.Manager;
using TKingEngine.Modules.Assets.Registry;
using TKingEngine.Modules.Texture.Contracts;

namespace TKingEngine.Modules.Assets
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
        ///         <seealso cref="IAssetLoader"/>
        ///         <seealso cref="IAssetsContract"/>
    ///     </para>
    /// </remarks>
    internal sealed class AssetsModule :
        IModule,
        IAssetsContract,
        IAssetLoader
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

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "Assets";
        public IReadOnlyCollection<string> Dependencies { get; } = [];
        public ModuleDisposalAffinity DisposalAffinity
            => ModuleDisposalAffinity.Platform;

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
        // CONTRACT SURFACE
        // ════════════════════════════════════════════════════════════════════════════════
        IAssets IAssetsContract.Assets => Assets;

        IAssetLoader IAssetsContract.Loader => Loader;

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

            // ═══ Discover the engine asset root from the application binary's directory hierarchy.
            // ═══ Engine assets are packaged in an 'engine-assets/' directory alongside the binary.
            string? engineRoot = DiscoverEngineAssetRoot();
            if (engineRoot is not null)
            {
                assetLoader.RegisterMount(AssetLoader.EngineMountId, engineRoot);
                _logger.Info(
                    LogCategory,
                    LogContext,
                    $"Engine asset root registered: '{engineRoot}'."
                );
            }

            else
            {
                assetLoader.RegisterMount(AssetLoader.EngineMountId);
                _logger.Warn(LogCategory, LogContext,
                    "Engine asset root 'engine-assets/' was not found near the application binary. " +
                    "Engine-owned assets will not be available until it is present."
                );
            }

            Loader   = assetLoader;
            Manager  = new AssetManager();
            Registry = new AssetTypeRegistry();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public void Configure()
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
        /// <param name="services">Composition services used to resolve asset contributors.</param>
        public void Wire(IModuleContext modules, IServiceContext services)
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            foreach (IAssetTypeContributor contributor in modules.GetContracts<IAssetTypeContributor>())
                contributor.RegisterAssetTypes(Registry);

            Facade = new AssetsFacade(
                Registry,
                Loader,
                modules.GetContract<ITextureAssetContract>()
            );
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
        }

        public void Disposed()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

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

        string? IAssetLoader.ResolveAssetPath(string path) => Loader.ResolveAssetPath(path);
        byte[] IAssetLoader.LoadBinaryAsset(string path) => Loader.LoadBinaryAsset(path);
        string IAssetLoader.LoadTextAsset(string path) => Loader.LoadTextAsset(path);
        void IAssetLoader.ClearCachedPath(string path) => Loader.ClearCachedPath(path);
        bool IAssetLoader.TryGetLogicalPath(string physicalPath, out string? logicalKey)
            => Loader.TryGetLogicalPath(physicalPath, out logicalKey);
        IReadOnlyList<string> IAssetLoader.GetMountRoots(string mountId) => Loader.GetMountRoots(mountId);
        IReadOnlyList<string> IAssetLoader.EnumerateFiles(string mountedDirectory, string searchPattern)
            => Loader.EnumerateFiles(mountedDirectory, searchPattern);
    }
}
