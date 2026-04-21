using TKingEngine.Abstractions.Engine.Core.Window;
using TKingEngine.Abstractions.Game;
using TKingEngine.Core.Engine;
using TKingEngine.Core.Events;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Time;
using TKingEngine.Core.Window;
using TKingEngine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Windowing.SilkNet;

namespace TKingEngine.Root.Engine
{
    public static class Bootstrapper
    {
        public static TKingEngine Create(IGame game)
        {
            var windowSettings = new WindowSettings();
            var glSettings = new OpenGLSettings();
            var logger = new ConsoleLogger();

            var eventBus = new EventBus();
            var time = new TimeManager();
            IWindow window = new SilkNetWindow(windowSettings, glSettings, logger);
            var windowManager = new WindowManager(window);

            var context = new EngineContext(eventBus, time, time, windowManager);

            var loop = new EngineLoop(context);

            return new TKingEngine(loop);
        }
    }
}