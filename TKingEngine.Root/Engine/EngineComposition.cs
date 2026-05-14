using TKingEngine.Abstractions.Core.Engine.Game;
using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Window;

using TKingEngine.Core.Engine;
using TKingEngine.Core.Events;
using TKingEngine.Core.Game;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Time;
using TKingEngine.Core.Window;

using TKingEngine.Infrastructure.Cursor;
using TKingEngine.Infrastructure.Input.SilkNet;
using TKingEngine.Infrastructure.Input.SilkNet.Devices;
using TKingEngine.Infrastructure.Input.SilkNet.Devices.Mouse;
using TKingEngine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Windowing.SilkNet;

using TKingEngine.Modules.Cursor;
using TKingEngine.Modules.Input;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;


namespace TKingEngine.Root.Engine
{
    public sealed class EngineComposition
    {/*
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        public CoreBundle   Core   { get; private set; } = null!;
        public WindowBundle Window { get; private set; } = null!;
        public InputBundle  Input  { get; private set; } = null!;
        public CursorBundle Cursor { get; private set; } = new();

        public TKingEngine Build(IGame game)
        {
            BuildCore();
            BuildWindow();
            BuildInput();
            Wire(game);
            return Start(game);
        }

        // ════════════════════════════════════════════════════════════
        // BUILDCORE
        // ════════════════════════════════════════════════════════════
        private void BuildCore()
        {
            var logger = new ConsoleLogger();

            var eventBus = new EventBus();

            var time = new TimeManager();

            Core = new CoreBundle
            {
                Logger = logger,
                EventBus = eventBus,
                Time = time
            };

            Core.Logger.Info("[ENGINE][Composition] Core Build");
        }

        // ════════════════════════════════════════════════════════════
        // BUILDWINDOW
        // ════════════════════════════════════════════════════════════
        private void BuildWindow()
        {
            var window = new SilkNetWindow(
                new WindowSettings(),
                new OpenGLSettings(),
                Core.Logger
            );

            Window = new WindowBundle
            {
                Window = window
            };
        }

        // ════════════════════════════════════════════════════════════
        // BUILDINPUT
        // ════════════════════════════════════════════════════════════
        private void BuildInput()
        {
            var state = new InputState(Core.Logger);
            var registry = new InputRegistry(Core.Logger);

            var analyzer = new InputAnalyzer(
                state,
                Core.Logger
            );

            var contextManager = new InputContextManager(
                registry, Core.Logger
            );

            var manager = new InputManager(
                    Core.Logger,
                    state,
                    analyzer,
                    registry
            );

            var queryService = new InputQueryService(
                registry,
                contextManager
            );

            Input = new InputBundle
            {
                State          = state,
                Analyzer       = analyzer,
                Registry       = registry,
                ContextManager = contextManager,
                Manager        = manager,
                QueryService   = queryService
            };
        }

        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        private void Wire(IGame game)
        {
            // ════════════════════════════════════════════════════════════
            // WINDOW MANAGER
            // ════════════════════════════════════════════════════════════
            var windowManager = new WindowManager(
                Window.Window
            );

            Window.Manager = windowManager;

            // ════════════════════════════════════════════════════════════
            // WINDOW LOADED
            // ════════════════════════════════════════════════════════════
            windowManager.Loaded += () =>
            {
                InitializeRuntimeInput();

                var gameContext = BuildGameContext();

                Core.Logger.Info("[ENGINE][Composition] Initializing game");

                game.Initialize(gameContext);

            };
        }

        // ════════════════════════════════════════════════════════════
        // RUNTIME INPUT
        // ════════════════════════════════════════════════════════════
        private void InitializeRuntimeInput()
        {
            var inputContext = Window.Window.CreateInput();

            var devices = SilkNetInputFactory.Create(
                inputContext,
                Core.Logger,
                new InputDeviceConfig
                {
                    EnableKeyboard = true,
                    EnableMouse = true,
                    EnableGamepad = false
                }
            );

            Input.Manager.AttachDevices(devices);

            InitializeCursor(devices);

            Core.Logger.Info("[ENGINE][Composition] Input devices attached");
        }

        // ════════════════════════════════════════════════════════════
        // CURSOR
        // ════════════════════════════════════════════════════════════
        private void InitializeCursor(IEnumerable<Abstractions.Input.Devices.IInputDevice> devices)
        {
            var mouse = devices
                .OfType<MouseDevice>()
                .FirstOrDefault();

            if (mouse?.RawMouse is null)
                return;

            var controller = new CursorController(
                Window.Window,
                mouse.RawMouse,
                mouse
            );

            Cursor.Manager = new CursorManager(
                controller,
                Core.Logger
            );
        }

        // ════════════════════════════════════════════════════════════
        // GAME CONTEXT
        // ════════════════════════════════════════════════════════════
        private GameContext BuildGameContext()
        {
            return new GameContext(
                Core.Logger,
                Input.QueryService,
                Input.Registry,
                Input.ContextManager,
                Cursor.Manager,
                Core.Time
            );
        }

        // ════════════════════════════════════════════════════════════
        // START
        // ════════════════════════════════════════════════════════════
        private TKingEngine Start(IGame game)
        {
            var context = new EngineContext(
                Core.EventBus,
                Core.Time,
                Core.Time,
                Window.Manager
            );

            var loop = new EngineLoop(
                context,
                game,
                Core.Logger
            );

            // ════════════════════════════════════════════════════════════
            // INPUT LIFECYCLE
            // ════════════════════════════════════════════════════════════
            loop.Lifecycle.Register((IInitializable)Input.Manager);
            loop.Lifecycle.RegisterPreUpdate(Input.Manager);
            loop.Lifecycle.RegisterPostUpdate(Input.Manager);
            loop.Lifecycle.Register((IDisposable)Input.Manager);

            loop.Lifecycle.Register((IDisposable)Input.QueryService);

            Core.Logger.Info("[ENGINE][Composition] Composition complete");

            return new TKingEngine(loop);
        }
    */
    }
}
