using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Texture;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Modules.Assets.Facade;
using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Assets.Manager;
using TKingEngine.Modules.Assets.Registry;
using TKingEngine.Modules.Texture.Loader;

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
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category assigned to the input module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifying this assets module.</i></summary>
        private static readonly string      LogContext  = nameof(AssetsModule);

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

            this.logger = logger;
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
            logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            Loader   = new AssetLoader(logger);
            Manager  = new AssetManager();
            Registry = new AssetTypeRegistry();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public void Config()
        {
            logger.Debug(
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

            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            var textureModule = context.Get<TextureModule>();

            if (context.TryGet<ShaderModule>(out var shaderModule))
                Registry.Register(path => shaderModule!.Loader.Load(path));
            Registry.Register<ITexture>(new TextureLoader(
                logger,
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
            logger.Info(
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
            logger.Debug(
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

            logger.Debug(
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
            // Assets do not own independent runtime activity.
        }

        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Facade   = null!;
            Manager  = null!;
            Registry = null!;
            Loader   = null!;

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
