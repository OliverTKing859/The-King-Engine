using TKingEngine.API.Graphics;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Window;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Graphics.Backend;
using TKingEngine.Graphics.Data;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window;

using TKingEngine.Modules.Graphics.Facade;
using TKingEngine.Modules.Graphics.Manager;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Owns graphics composition, surface projection, and backend lifetime.
    /// </summary>
    internal sealed class GraphicsModule : IModule
    {
        private readonly ILogger logger;
        private readonly GraphicsSettings settings;
        private readonly GraphicsConfig config;
        private readonly IGraphicsBackendFactory backendFactory;

        private IWindowContext windowContext = null!;
        private IWindow window = null!;

        public string Name => "Graphics";

        public IGraphicsManager Manager { get; private set; } = null!;

        public GraphicsFacade Facade { get; private set; } = null!;

        public IGraphics Graphics => Facade;

        public GraphicsModule(
            ILogger logger,
            GraphicsSettings settings,
            GraphicsConfig config,
            IGraphicsBackendFactory backendFactory
        )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(config);
            ArgumentNullException.ThrowIfNull(backendFactory);

            this.logger = logger;
            this.settings = settings;
            this.config = config;
            this.backendFactory = backendFactory;
        }

        public void Build()
        {
            Manager = new GraphicsManager(backendFactory, settings, config, logger);
            Facade = new GraphicsFacade(Manager);
        }

        public void Config()
        {
            logger.Debug(LogCategory.Root, nameof(GraphicsModule), "Configuration supplied at construction.");
        }

        public void Wire(IModuleContext context, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);

            WindowModule windowModule = context.Get<WindowModule>();
            windowContext = windowModule.Context;
            window = windowModule.Window;
        }

        public void Validate()
        {
            if (Manager is null || Facade is null)
                throw new InvalidOperationException("The graphics module was not built.");

            if (windowContext is null || window is null)
                throw new InvalidOperationException("The graphics window dependency was not wired.");
        }

        public void Activate()
        {
            var native = windowContext.GetNativeHandle();
            var size = window.Size;

            var surface = new GraphicsSurfaceInfo(
                new GraphicsNativeWindowHandle(
                    native.Hwnd,
                    native.HInstance,
                    native.Display,
                    native.XWindow,
                    native.WaylandDisplay,
                    native.WaylandSurface,
                    native.NSWindow
                ),
                new GraphicsExtent(
                    (uint)Math.Max(1, size.X),
                    (uint)Math.Max(1, size.Y)
                )
            );

            Manager.AttachSurface(surface);
        }

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            registry.RegisterInitializable(Manager);
        }

        public void Dispose()
        {
            Manager?.Dispose();

            Manager = null!;
            Facade = null!;
            windowContext = null!;
            window = null!;
        }
    }
}
