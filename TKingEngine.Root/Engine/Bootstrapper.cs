using TKingEngine.Abstractions.Engine.Core;
using TKingEngine.Abstractions.Engine.Core.EngineDebug;
using TKingEngine.Abstractions.Engine.Core.Window;
using TKingEngine.Abstractions.Game;

using TKingEngine.Core.Engine;
using TKingEngine.Core.Events;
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
            var windowSettings = new WindowSettings();
            var glSettings = new OpenGLSettings();
            ILogger logger = new ConsoleLogger();

            // ════════════════════════════════════════════════════════════
            // WINDOW
            // ════════════════════════════════════════════════════════════
            var eventBus = new EventBus();
            var time = new TimeManager();
            var window = new SilkNetWindow(windowSettings, glSettings, logger);
            var windowManager = new WindowManager(window);

            // ════════════════════════════════════════════════════════
            // CONTEXT + LOOP
            // ════════════════════════════════════════════════════════
            var context = new EngineContext(eventBus, time, time, windowManager);
            var loop = new EngineLoop(context);

            // ════════════════════════════════════════════════════════
            // INPUT
            // ════════════════════════════════════════════════════════
            var inputManager = new InputManager(logger);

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

            return new TKingEngine(loop);
        }
    }
}