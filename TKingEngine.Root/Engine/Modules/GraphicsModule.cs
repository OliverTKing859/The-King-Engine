using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Graphics;
using TKingEngine.API.Module.Window;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Graphics.Backend.Services;
using TKingEngine.Internal.Configuration;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;
using TKingEngine.Mathematics.Albredo.Vector2;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window;

using TKingEngine.Modules.Graphics.Binding;
using TKingEngine.Modules.Graphics.Facade;
using TKingEngine.Modules.Graphics.Manager;
using TKingEngine.Modules.Shader.Binary;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Owns graphics composition, presentation target projection, and backend lifetime binding for the current runtime path.
    /// </summary>
    /// <remarks>
    ///     The dependency on the window module represents the current presentation boundary.
    ///     The dependency on the shader module is transitional and retained only for the legacy backend bootstrap flow.
    ///     The module remains the engine composition entry point for future graphics concepts such as
    ///     device, surface, and presenter ownership.
    /// </remarks>
    internal sealed class GraphicsModule : IModule
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger instance used for graphic module lifecycle diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category associated with root-level engine module operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifier for the graphic module.</i></summary>
        private static readonly string      LogContext  = nameof(GraphicsModule);
        private readonly GraphicsSettings settings;
        private GraphicsConfig config;
        private readonly ConfigurationData? engineConfiguration;
        private readonly ConfigurationData? engineSettings;
        private ConfigurationData? configuredEngineConfiguration;
        private ConfigurationData? configuredEngineSettings;
        private readonly GraphicsBackendBinding binding = new();

        private IGraphicsBackendServices backendServices = null!;
        private IShaderBinarySource shaderSource = null!;
        private IWindowContext windowContext = null!;
        private IWindow window = null!;
        private Action<Vec2I<int>>? windowResizeHandler;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => "Graphics";

        public IGraphicsManager Manager { get; private set; } = null!;

        public GraphicsFacade   Facade { get; private set; } = null!;

        public IGraphics Graphics => Facade;

        internal ConfigurationData ExportSettings()
            => new(new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["Graphics"] = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["VSync"] = config.VSync
                }
            });

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsModule(
            ILogger          logger,
            GraphicsSettings settings,
            GraphicsConfig   config,
            ConfigurationData? engineConfiguration = null,
            ConfigurationData? engineSettings = null
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(config);

            this.logger   = logger;
            this.settings = settings;
            this.config   = config;
            this.engineConfiguration = engineConfiguration;
            this.engineSettings = engineSettings;

            logger.Debug(
                LogCategory,
                LogContext,
                "GraphicsModule constructed"
            );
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

            Manager = new GraphicsManager(logger, binding);
            Facade  = new GraphicsFacade();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public void Config()
        {
            configuredEngineConfiguration = engineConfiguration;
            configuredEngineSettings = engineSettings;

            if (configuredEngineSettings is not null
                && configuredEngineSettings.TryGet("Graphics", "VSync", out bool vsync))
                config = config with { VSync = vsync };

            logger.Debug(
                LogCategory,
                LogContext,
                "Graphics configuration accepted"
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
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);

            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            WindowModule windowModule = context.Get<WindowModule>();
            ShaderModule shaderModule = context.Get<ShaderModule>();

            var windowInstance = windowModule.Registry.Get(windowModule.WindowId);
            windowContext = windowInstance.Context;
            window        = windowInstance.Window;
            shaderSource  = shaderModule.Registry;

            backendServices = services.Get<IGraphicsBackendServices>();

            binding.AttachShaderSource(shaderSource);

            windowResizeHandler = size => Manager.Resize(new GraphicsExtent2D(
                (uint)Math.Max(0, size.X),
                (uint)Math.Max(0, size.Y)));
            window.OnResize += windowResizeHandler;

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
                "Validating graphics module."
            );

            if (Manager is null)
                throw new InvalidOperationException(
                    "Graphics manager is not initialized."
            );

            if (Facade is null)
                throw new InvalidOperationException(
                    "Graphics facade is not initialized."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Activate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            var native = windowContext.GetNativeHandle();
            var size = window.Size;

            var surface = new PresentationDescription(
                new GraphicsNativeWindowHandle(
                    native.Hwnd,
                    native.HInstance,
                    native.Display,
                    native.XWindow,
                    native.WaylandDisplay,
                    native.WaylandSurface,
                    native.NSWindow
                ),
                new GraphicsExtent2D(
                    (uint)Math.Max(1, size.X),
                    (uint)Math.Max(1, size.Y)
                )
            );

            // ═══ Resolve backend via infrastructure Resolver → Services → Context pattern
            var resolver = backendServices.CreateResolver(surface, config, logger);
            var backend = resolver.Resolve(settings);

            binding.AttachBackend(backend, surface.InitialExtent);

            logger.Info(
                LogCategory,
                LogContext,
                "Activate completed"
            );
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

            registry.RegisterInitializable(Manager);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            if (window is not null && windowResizeHandler is not null)
                window.OnResize -= windowResizeHandler;

            Manager?.Dispose();

            Manager       = null!;
            Facade        = null!;

            binding.Reset();
            windowContext = null!;
            window        = null!;
            windowResizeHandler = null;
            shaderSource  = null!;

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
