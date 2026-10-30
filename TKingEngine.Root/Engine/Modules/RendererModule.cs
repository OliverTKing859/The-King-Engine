using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Renderer;
using TKingEngine.API.Module.Shader;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Renderer.Facade;
using TKingEngine.Modules.Renderer.Manager;
using TKingEngine.Modules.Renderer.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Connects the current graphics frame submission adapter to the engine render lifecycle.
    /// </summary>
    /// <remarks>
    ///     This module currently wires the legacy render bridge and does not yet represent
    ///     the final renderer architecture planned for later phases.
    /// </remarks>
    internal sealed class RendererModule : IModule
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger instance used for graphic module lifecycle diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category associated with root-level engine module operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifier for the graphic module.</i></summary>
        private static readonly string      LogContext  = nameof(RendererModule);
        /// <summary>Asset access used to preload engine-owned overlay shaders during Activate.</summary>
        private IAssets? engineAssets;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => "Renderer";

        public IRendererManager Manager { get; private set; } = null!;

        public RendererFacade Facade { get; private set; } = null!;

        internal RendererConfig Settings { get; private set; } = new();

        public IRenderer Renderer => Facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RendererModule(ILogger logger)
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
        public void Build()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            Manager = new RendererManager(logger);
            Facade = new RendererFacade(Manager);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public void Config()
        {
            if (Settings.Hz < 0 || double.IsNaN(Settings.Hz) || double.IsInfinity(Settings.Hz))
                throw new InvalidOperationException("Renderer.Hz must be zero or a finite positive value.");

            logger.Debug(
                LogCategory,
                LogContext,
                "Config skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Wire(
            IModuleContext  context,
            IServiceContext services
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);

            Manager.AttachThreadingContext(services.Get<IEngineThreadingContext>());
            Manager.Attach(context.Get<GraphicsModule>().Manager);
            Manager.AttachMeshDataCapture(
                context.Get<MeshModule>().Manager.CaptureRenderData);
            Manager.AttachMeshBindingFactory(
                context.Get<MeshModule>().Manager.CreateBinding
            );
            Manager.AttachTextureDataCapture(
                context.Get<TextureModule>().Manager.CaptureRenderData);
            Manager.AttachMaterialResourceSetFactory(
                context.Get<TextureModule>().Manager.CreateResourceSet
            );

            engineAssets = context.Get<AssetsModule>().Assets;

            logger.Info(
                LogCategory,
                LogContext,
                "Wire completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validating renderer module."
            );

            if (Manager is null)
                throw new InvalidOperationException(
                    "The renderer module was not built."
            );

            if (Facade is null)
                throw new InvalidOperationException(
                    "The renderer facade was not built."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Activate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Renderer activation delegated to Graphics."
            );

            LoadEngineOverlayShaders();
        }

        private void LoadEngineOverlayShaders()
        {
            if (engineAssets is null)
            {
                logger.Error(LogCategory, LogContext,
                    "Cannot preload engine overlay shaders: asset system not available.");
                return;
            }

            try
            {
                engineAssets.Load<IShader>("engine://shaders/imgui/imgui.vert");
                engineAssets.Load<IShader>("engine://shaders/imgui/imgui.frag");

                logger.Info(LogCategory, LogContext, "Engine overlay shaders loaded.");
            }
            catch (FileNotFoundException ex)
            {
                throw new InvalidOperationException(
                    "Engine overlay shaders could not be found in the engine asset mount. " +
                    "Ensure 'engine-assets/base/shaders/imgui/' is present in the output directory.",
                    ex);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
            );

            registry.RegisterRender(Manager);
            registry.RegisterFramePreparer(Manager);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Shutdown()
            => Manager?.Shutdown();

        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager = null!;
            Facade  = null!;
            engineAssets = null;

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
