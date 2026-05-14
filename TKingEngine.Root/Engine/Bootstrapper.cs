using TKingEngine.Abstractions.Core.Engine.Game;
using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Logger;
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
    /// <summary>
    ///     Composes and wires all engine dependencies before handing control
    ///     to the <see cref="TKingEngine"/> runtime.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the manual dependency-injection root for the entire engine stack.
    ///         All four engine layers (<c>Abstractions</c>, <c>Core</c>, <c>Infrastructure</c>,
    ///         <c>Modules</c>) converge here; no other class should reference more than two layers.
    ///     </para>
    ///     <para>
    ///         Construction order matters: core primitives first, window second,
    ///         context and loop third, input fourth, deferred window callbacks last.
    ///         Altering the order may produce null-reference errors at runtime.
    ///     </para>
    /// </remarks>
    public static class Bootstrapper
    {/*
        // ════════════════════════════════════════════════════════════
        // FACTORY
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Constructs a fully wired <see cref="TKingEngine"/> instance for
        ///     the supplied <paramref name="game"/>.
        /// </summary>
        /// <param name="game">
        ///     The <see cref="IGame"/> implementation to run inside the engine.
        ///     <see cref="IGame.Initialize"/> is called at the end of this method,
        ///     before the native window opens.
        /// </param>
        /// <returns>
        ///     A <see cref="TKingEngine"/> ready to be started via <see cref="TKingEngine.Run"/>.
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         Input device attachment is intentionally deferred to the
        ///         <see cref="WindowManager.Loaded"/> event because <c>Silk.NET</c>
        ///         requires an active OpenGL context before an input context can be created.
        ///     </para>
        ///     <para>
        ///         The <see cref="TimeManager"/> implements both <see cref="IClock"/>
        ///         and <see cref="ITimeStep"/> and is therefore passed twice to
        ///         <see cref="EngineContext"/> — once for each role.
        ///     </para>
        /// </remarks>
        public static TKingEngine Create(IGame game)
        {
            // ════════════════════════════════════════════════════════════
            // CORE DEPENDENCIES
            // ════════════════════════════════════════════════════════════
            var eventBus = new EventBus();
            var time = new TimeManager();

            ILogger logger = new ConsoleLogger();

            logger.Info("[ENGINE] Bootstrapper started");

            // ════════════════════════════════════════════════════════════
            // WINDOW
            // ════════════════════════════════════════════════════════════
            var window = new SilkNetWindow(
                new WindowSettings(),
                new OpenGLSettings(),
                logger
            );

            var windowManager = new WindowManager(window);

            // ════════════════════════════════════════════════════════════
            // INPUT CORE
            // ════════════════════════════════════════════════════════════
            var inputState = new InputState(logger);
            var inputAnalyzer = new InputAnalyzer(inputState, logger);
            var inputRegistry = new InputRegistry(logger);

            var inputContextManager = new InputContextManager(inputRegistry, logger);

            var inputManager = new InputManager(
                logger,
                inputState,
                inputAnalyzer,
                inputRegistry
            );

            var inputQueryService = new InputQueryService(
                inputRegistry,
                inputContextManager
            );

            // ════════════════════════════════════════════════════════════
            // CURSOR (deferred dependency)
            // ════════════════════════════════════════════════════════════
            CursorManager? cursorManager = null;

            // ════════════════════════════════════════════════════════════
            // ENGINE LOOP
            // ════════════════════════════════════════════════════════════
            var engineContext = new EngineContext(
                eventBus,
                time,
                time,
                windowManager
            );

            var loop = new EngineLoop(
                engineContext,
                game,
                logger
            );

            // ════════════════════════════════════════════════════════════
            // WINDOW LOADED (GL context ready)
            // ════════════════════════════════════════════════════════════
            windowManager.Loaded += () =>
            {
                logger.Info("[ENGINE] Window loaded — attaching input devices.");

                var inputContext = window.CreateInput();

                var devices = SilkNetInputFactory.Create(
                    inputContext,
                    logger,
                    new InputDeviceConfig
                    {
                        EnableKeyboard = true,
                        EnableMouse = true,
                        EnableGamepad = false
                    }
                );

                inputManager.AttachDevices(devices);

                // ════════════════════════════════════════════════════════════
                // CURSOR
                // ════════════════════════════════════════════════════════════
                var mouse = devices.OfType<MouseDevice>().FirstOrDefault();

                if (mouse?.RawMouse is not null)
                {
                    var cursorController = new CursorController(
                        window,
                        mouse.RawMouse,
                        mouse
                    );

                    cursorManager = new CursorManager(
                        cursorController,
                        logger
                    );
                }

                // ════════════════════════════════════════════════════════════
                // GAME CONTEXT (CLEAN DI)
                // ════════════════════════════════════════════════════════════
                var gameContext = new GameContext(
                    logger,
                    inputQueryService,
                    inputRegistry,
                    inputContextManager,
                    cursorManager,
                    time
                );

                logger.Info("[ENGINE] Initializing game.");
                game.Initialize(gameContext);
            };

            // ════════════════════════════════════════════════════════════
            // LIFECYCLE REGISTRATION
            // ════════════════════════════════════════════════════════════
            // ═══ InputManager participates in Init, PreUpdate, PostUpdate, and Dispose phases.
            loop.Lifecycle.Register((IInitializable)inputManager);
            loop.Lifecycle.RegisterPreUpdate(inputManager);
            loop.Lifecycle.RegisterPostUpdate(inputManager);
            loop.Lifecycle.Register((IDisposable)inputManager);

            loop.Lifecycle.Register(inputQueryService);

            if (cursorManager is not null)
                loop.Lifecycle.RegisterPreUpdate(cursorManager);

            logger.Info("[ENGINE] Bootstrap complete — engine ready.");

            return new TKingEngine(loop);
        }
    */
    }
}
