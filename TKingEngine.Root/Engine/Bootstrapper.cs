using TKingEngine.Abstractions.Engine.Core;
using TKingEngine.Abstractions.Engine.Core.Logger;
using TKingEngine.Abstractions.Engine.Core.Window;
using TKingEngine.Abstractions.Game;
using TKingEngine.Abstractions.Input;

using TKingEngine.Core.Engine;
using TKingEngine.Core.Events;
using TKingEngine.Core.Game;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Time;
using TKingEngine.Core.Window;

using TKingEngine.Infrastructure.Input.SilkNet;
using TKingEngine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Windowing.SilkNet;

using TKingEngine.Modules.Input;

namespace TKingEngine.Root.Engine
{
    public static class Bootstrapper
    {
        public static TKingEngine Create(IGame game)
        {
            // ════════════════════════════════════════════════════════════
            // CORE DEPENDENCIES
            // ════════════════════════════════════════════════════════════
            var services = new EngineServices();

            var eventBus = new EventBus();
            var time = new TimeManager();

            ILogger logger = new ConsoleLogger();

            // ════════════════════════════════════════════════════════════
            // WINDOW
            // ════════════════════════════════════════════════════════════
            var windowSettings = new WindowSettings();
            var glSettings = new OpenGLSettings();
            var window = new SilkNetWindow(windowSettings, glSettings, logger);
            var windowManager = new WindowManager(window);

            // ════════════════════════════════════════════════════════
            // CONTEXT + LOOP
            // ════════════════════════════════════════════════════════
            var context = new EngineContext(services, eventBus, time, time, windowManager);
            var loop = new EngineLoop(context, game);


            // ════════════════════════════════════════════════════════
            // INPUT
            // ════════════════════════════════════════════════════════
            var inputManager = new InputManager(logger);

            services.Add<IInput>(inputManager);

            var gameContext = new GameContext(
                logger,
                inputManager,
                time
            );

            // ════════════════════════════════════════════════════════
            // WINDOW
            // ════════════════════════════════════════════════════════
            windowManager.Loaded += () =>
            {
                var inputContext = window.CreateInput();
                var devices = SilkNetInputFactory.Create(inputContext, logger);
                inputManager.AttachDevices(devices);
            };

            // ════════════════════════════════════════════════════════
            // LIFECYCLE REGISTRIERUNG
            // ════════════════════════════════════════════════════════
            loop.Lifecycle.Register((IInitializable)inputManager);
            loop.Lifecycle.RegisterPreUpdate(inputManager);
            loop.Lifecycle.RegisterPostUpdate(inputManager);
            loop.Lifecycle.Register((IDisposable)inputManager);

            // ════════════════════════════════════════════════════════
            // Game
            // ════════════════════════════════════════════════════════
            game.Initialize(gameContext);

            return new TKingEngine(loop);
        }
    }
}