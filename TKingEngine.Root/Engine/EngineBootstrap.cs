using TKingEngine.API.Core.Game;
using TKingEngine.API.Core.Event;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Core.Events;
using TKingEngine.Core.Context;
using TKingEngine.Core.Game;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Loop.Registry;
using TKingEngine.Core.Orchestrator;
using TKingEngine.Composition.Game.Context;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Modules.Composition;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Composition.Services.Registry;
using TKingEngine.Graphics.API.SilkNet.Vulkan.Settings;
using TKingEngine.Graphics.Backend.Services;
using TKingEngine.Infrastructure.Cursor.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Cursor.Backend.Services;
using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Infrastructure.Image.Backend.Services;
using TKingEngine.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Input.Backend.Services;
using TKingEngine.Infrastructure.Window.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.Backend.Services;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Time;
using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Input.Backend.Settings;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window.Backend.Settings;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Modules.Configuration;
using TKingEngine.Root.Engine.Modules;
using EngineGraphicsConfig = TKingEngine.Internal.Graphics.Config.GraphicsConfig;
using EngineInputConfig = TKingEngine.Internal.Input.Backend.Config.InputConfig;
using EngineWindowConfig = TKingEngine.Internal.Window.Config.WindowConfig;
using EngineWindowDevice = TKingEngine.Internal.Window.Device.IWindowDevice;
using Vec2I = TKingEngine.Mathematics.Albredo.Vector2.Vec2I<int>;

namespace TKingEngine.Root.Engine
{
    /// <summary>
    ///     🚀 <b>Root composition entry point</b> coordinating composition and runtime creation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The bootstrap class serves as the initial coordination routine that executes at startup.
    ///         It requests the selected composition, prepares its lifecycle, and delegates
    ///         runtime construction to the composition runtime builder.
    ///     </para>
    ///
    ///     <para>
    ///         <b>Core Responsibilities:</b>
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🏗️ <i>Instantiates and registers engine modules in the orchestrator.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🔌 <i>Wires inter-module backend services and contexts.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🩷 <i>Coordinates sequential pre-runtime lifecycle phases (Build, Config, Wire, Validate).</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🪟 <i>Binds window lifecycle callbacks to operational loops and disposal events.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🎮 <i>Powers application-specific initialization on load.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         <b>Non-Responsibilities:</b>
    ///         <list type="bullet">
    ///             <item>
    ///                 <description><i>Defining specific module behaviors or direct component loops.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description><i>Managing active frame ticking or performance measurement during runtime.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
        ///         <seealso cref="IGame"/>
    ///         <seealso cref="EngineOrchestrator"/>
    ///         <seealso cref="EngineContext"/>
    ///         <seealso cref="EngineLoop"/>
    ///     </para>
    /// </remarks>
    internal sealed class EngineBootstrap
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger for bootstrap diagnostics and lifecycle tracing.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>🎆 <i>Engine event bus for inter-system decoupling.</i></summary>
        private readonly IEventBus   eventBus;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineBootstrap"/> class.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This sets up the basic event distribution systems and timeline managers
        ///         before the full infrastructure modules are registered.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🖨️ <i>Engine-wide logging provider for bootstrap tracking.</i></param>
        public EngineBootstrap(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;

            eventBus    = new EventBus();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Builds and wires a fully initialized engine instance from the defined game logic.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This routing function constructs the entire service ecosystem by registering module singletons,
        ///         running prerequisite build/config routines, registering system backends, and attaching loaded/closed
        ///         listeners to the window lifetime loop.
        ///     </para>
        ///     <para>
        ///         After engine modules are activated, the game entry point receives its resolved
        ///         <see cref="IGame"/> through <see cref="IGame.Initialize"/>.
        ///         The public game update methods are adapted to the internal tick
        ///         lifecycle without exposing those lifecycle contracts to the game.
        ///     </para>
        ///     <para>
        ///         ⛔ Main-Thread <b>ONLY</b>.
        ///     </para>
        /// </remarks>
        /// <param name="game">🎮 <i>Game specification supplying custom runtime initialization.</i></param>
        /// <returns>🧱 <i>A configured, runnable engine wrapper instance.</i></returns>
        public TKingEngine Build(IGame game)
            => Build(game, new GameInstanceId(1), new GameConfig());

        internal TKingEngine Build(
            IGame game,
            GameInstanceId gameInstanceId,
            GameConfig gameConfig)
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(gameConfig);

            EngineOrchestrator orchestrator = EngineOrchestrator.Create(logger);

            var configuration = new ConfigModule();
            var time = new TimeModule(logger);
            var window = new WindowModule(
                logger,
                new SilkNetWindowSettings(),
                new EngineWindowConfig());
            var input = new InputModule(
                logger,
                new SilkNetInputSettings(),
                new EngineInputConfig());
            var cursor = new CursorModule(
                logger,
                new SilkNetCursorSettings());
            var shader = new ShaderModule(logger);
            var graphics = new GraphicsModule(
                logger,
                new VulkanSettings(),
                new EngineGraphicsConfig());
            var assets = new AssetsModule(logger);
            var mesh = new MeshModule(logger);
            var texture = new TextureModule(logger);
            var material = new MaterialModule(logger);
            var camera = new CameraModule(logger);
            var renderer = new RendererModule(logger);

            orchestrator.Register(configuration);
            orchestrator.Register(time);
            orchestrator.Register(window);
            orchestrator.Register(input);
            orchestrator.Register(cursor);
            orchestrator.Register(shader);
            orchestrator.Register(graphics);
            orchestrator.Register(assets);
            orchestrator.Register(mesh);
            orchestrator.Register(texture);
            orchestrator.Register(material);
            orchestrator.Register(camera);
            orchestrator.Register(renderer);

            orchestrator.ServiceRegistry.Register<IEventBus>(eventBus);
            orchestrator.ServiceRegistry.Register<IWindowBackendServices>(
                new WindowBackendServices());
            orchestrator.ServiceRegistry.Register<IInputBackendServices>(
                new InputBackendServices());
            orchestrator.ServiceRegistry.Register<ICursorBackendServices>(
                new CursorBackendServices());
            orchestrator.ServiceRegistry.Register<IImageBackendServices>(
                new ImageBackendServices());
            orchestrator.ServiceRegistry.Register<IGraphicsBackendServices>(
                new GraphicsBackendServices());

            orchestrator.RunBuildPhase();
            orchestrator.RunConfigPhase();
            orchestrator.RunWirePhase();
            orchestrator.RunValidatePhase();

            IEngineTime engineTime = time.Manager;
            var engineContext = new EngineContext(
                eventBus,
                engineTime,
                engineTime,
                engineTime);
            var windowAdapter = new WindowLoopAdapter(
                window.Registry.Get(window.WindowId).Device);
            var loop = new EngineLoop(
                engineContext,
                time.Manager,
                windowAdapter,
                window.WindowId,
                logger);

            GameContext gameContext = new(
                gameInstanceId,
                logger,
                configuration.Configuration,
                new BaselineRuntimeSettings(),
                time.Time,
                input.Input,
                cursor.Cursor,
                window.Registry.Get(window.WindowId).Facade,
                camera.Camera,
                assets.Assets,
                mesh.Facade,
                texture.Facade,
                shader.Shader,
                material.Facade,
                renderer.Renderer);
            var gameAdapter = new GameLifecycleAdapter(game, gameContext);
            loop.Lifecycle.RegisterUpdate(gameAdapter);
            loop.Lifecycle.RegisterFixedUpdate(gameAdapter);

            Action? loaded = null;
            loaded = () =>
            {
                windowAdapter.Loaded -= loaded;
                orchestrator.RunActivatePhase();
                orchestrator.RunRuntimePhase(
                    new RuntimeRegistry(new EngineLoopRegistry(loop.Lifecycle)));
                game.Initialize(gameContext);
            };
            windowAdapter.Loaded += loaded;
            windowAdapter.CloseRequested += orchestrator.RunDisposePhase;

            return new TKingEngine(
                loop,
                logger,
                game,
                orchestrator.RunDisposePhase,
                gameInstanceId,
                gameConfig);
        }

        private sealed class WindowLoopAdapter : IEngineLoopWindow
        {
            private readonly EngineWindowDevice device;

            public WindowLoopAdapter(
                EngineWindowDevice device)
            {
                this.device = device ?? throw new ArgumentNullException(nameof(device));
            }

            public event Action? Loaded
            {
                add => device.Loaded += value;
                remove => device.Loaded -= value;
            }

            public event Action<double>? Updated
            {
                add => device.Updated += value;
                remove => device.Updated -= value;
            }

            public event Action<double>? Rendered
            {
                add => device.Rendered += value;
                remove => device.Rendered -= value;
            }

            public event Action? CloseRequested
            {
                add => device.CloseRequested += value;
                remove => device.CloseRequested -= value;
            }

            public event Action<Vec2I>? Resized
            {
                add => device.Resized += value;
                remove => device.Resized -= value;
            }

            public Vec2I ClientExtent
                => device.ClientExtent;

            public bool IsMinimized => device.IsMinimized;

            public void Close() => device.Close();

            public bool TryCenter() => device.TryCenter();

            public void Run() => device.Run();
        }

        private sealed class BaselineRuntimeSettings : IRuntimeSettings
        {
            public RuntimeSettingsChangeResult UpdateWindow(WindowSettingsChange change)
                => new(RuntimeSettingsChangeStatus.Unhandled);

            public RuntimeSettingsChangeResult Persist()
                => new(RuntimeSettingsChangeStatus.Unhandled);
        }
    }
}
