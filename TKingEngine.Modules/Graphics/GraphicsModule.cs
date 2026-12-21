using System.Runtime.InteropServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Graphics;

using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Configuration.Contracts;
using TKingEngine.Modules.Window.Contracts;

using TKingEngine.Internal.Shader.Binary;

using TKingEngine.Core.Module;
using TKingEngine.Core.Services;

using TKingEngine.Infrastructure.Graphics.Backend.Services;

using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;
using TKingEngine.Neutral.Graphics.Device;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Device;
using TKingEngine.Internal.Window;

using TKingEngine.Modules.Graphics.Binding;
using TKingEngine.Modules.Graphics.Facade;
using TKingEngine.Modules.Graphics.Manager;
using TKingEngine.Modules.Graphics.Config;

using TKingEngine.Infrastructure.Graphics.Presentation.Targets;

namespace TKingEngine.Modules.Graphics
{
    /// <summary>
    ///     Owns graphics composition, presentation target projection, and backend lifetime binding for the current runtime path.
    /// </summary>
    /// <remarks>
    ///     The dependency on the window module provides the presentation boundary.
    ///     The dependency on the shader module provides the shader source registry required by the graphics backend bootstrap flow.
    ///     The module is the engine composition entry point for device, surface, and presenter ownership.
    /// </remarks>
    internal sealed class GraphicsModule : IModule, IBackendServiceRegistrar,
        IGraphicsPlatformContract,
        IGraphicsDeviceProvider,
        IGraphicsPipelineInvalidationSink,
        IGraphicsDebugState
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger instance used for graphic module lifecycle diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category associated with root-level engine module operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifier for the graphic module.</i></summary>
        private static readonly string      LogContext  = nameof(GraphicsModule);
        private readonly GraphicsSettings _settings;
        private GraphicsConfig _config;
        private readonly GraphicsBackendBinding _binding = new();

        private IGraphicsBackendServices _backendServices = null!;
        private IShaderBinarySource _shaderSource = null!;
        private IWindowContext _windowContext = null!;
        private IWindowDevice _window = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => "Graphics";

        public IReadOnlyCollection<string> Dependencies { get; } = ["Configuration", "Window"];
        public TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => Manager is not null && Manager.RequiresRenderDisposal
                ? TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Render
                : TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Platform;

        public IGraphicsManager Manager { get; private set; } = null!;

        public GraphicsFacade   Facade { get; private set; } = null!;

        public IGraphics Graphics => Facade;

        public bool VerticesEnabled => Facade.VerticesEnabled;
        public bool IndicesEnabled => Facade.IndicesEnabled;
        public bool TexturesEnabled => Facade.TexturesEnabled;

        private GraphicsConfigurationService Configuration { get; set; } = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsModule(
            ILogger          logger,
            GraphicsSettings settings,
            GraphicsConfig   config
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(config);

            this._logger   = logger;
            this._settings = settings;
            this._config   = config;

            logger.Debug(
                LogCategory,
                LogContext,
                "GraphicsModule constructed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SERVICE REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void RegisterBackendServices(IServiceRegistry services)
            => services.Register<IGraphicsBackendServices>(new TKingEngine.Infrastructure.Graphics.Backend.Services.GraphicsBackendServices());

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        public void Build()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            Manager = new GraphicsManager(_logger, _binding);
            Facade  = new GraphicsFacade();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public void Configure()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Configuration preparation deferred to Wire"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Wire(IModuleContext modules, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);

            _logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            IConfigurationContract configuration = modules.GetContract<IConfigurationContract>();
            Configuration = new GraphicsConfigurationService(
                () => configuration.Configuration,
                _config);
            _config = Configuration.Prepare();

            IGraphicsWindowContract window = modules.GetContract<IGraphicsWindowContract>();
            _windowContext = window.Context;
            _window        = window.Device;
            _shaderSource  = modules.GetContract<IShaderBinarySource>();

            _backendServices = services.Get<IGraphicsBackendServices>();
            Manager.BindThreadingContext(services.Get<global::TKingEngine.Internal.Core.Threading.IEngineThreadingContext>());

            _binding.AttachShaderSource(_shaderSource);

            _logger.Info(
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
            _logger.Info(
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
            _logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            var native = _windowContext.GetNativeHandle();
            var size = _window.ClientExtent;

            INativePresentationTarget nativeTarget = BuildPresentationTarget(native);

            var surface = new PresentationDescription(
                nativeTarget,
                new GraphicsExtent2D(
                    (uint)Math.Max(1, size.X),
                    (uint)Math.Max(1, size.Y)
                )
            );

            // ═══ Resolve backend via infrastructure Resolver → Services → Context pattern
            var resolver = _backendServices.CreateResolver(surface, _config, _logger);
            var backend = resolver.Resolve(_settings);

            _binding.AttachBackend(backend, surface.InitialExtent);

            _logger.Info(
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

            _logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
            );

            registry.RegisterRenderInitializable(Manager);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONTRACT SURFACE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Resize(uint width, uint height)
            => Manager.Resize(new GraphicsExtent2D(width, height));

        public void Resize(GraphicsExtent2D extent)
            => Manager.Resize(extent);

        public GraphicsDevice? TryGetDevice()
            => Manager.TryGetDevice();

        public void RequestPipelineInvalidation(string vertexShaderLogicalPath)
            => Manager.RequestPipelineInvalidation(vertexShaderLogicalPath);

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Shutdown()
        {
            // ═══ Graphics runtime work is owned by the Render runtime, stopped before this phase.
        }

        public void Disposed()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager?.Dispose();
            Manager       = null!;
            Facade        = null!;

            _binding.Reset();
            _windowContext = null!;
            _window        = null!;
            _shaderSource  = null!;

            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Constructs the platform-specific <see cref="INativePresentationTarget"/> from the native window handle.
        ///     Platform detection and handle validation are centralized here.
        /// </summary>
        private INativePresentationTarget BuildPresentationTarget(INativeWindowHandle native)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                if (native.Hwnd is not { } hwnd)
                    throw new InvalidOperationException(
                        "Win32 HWND is not available from the native window handle on Windows."
                    );

                if (native.HInstance is not { } hinstance)
                    throw new InvalidOperationException(
                        "Win32 HINSTANCE is not available from the native window handle on Windows."
                    );

                return new Win32PresentationTarget(hwnd, hinstance);
            }

            throw new PlatformNotSupportedException(
                $"Native presentation target construction is not supported on platform: {RuntimeInformation.OSDescription}"
            );
        }
    }
}
