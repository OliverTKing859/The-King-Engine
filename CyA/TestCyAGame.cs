/*
using TKingEngine.Abstractions.Engine.Core.EngineDebug;
using TKingEngine.Abstractions.Game;
using TKingEngine.Abstractions.Input.Enums.ActionType;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;

namespace CyA
{
    public sealed class TestCyAGame
    {
        private readonly ILogger logger;

        public TestCyAGame(ILogger logger)
        {
            this.logger = logger;
        }
        public void Initialize(GameContext context)
        {
            var map = context.Input.Registry.CreateMap("Player");

            map.Register("Jump", InputActionType.Pressed)
                .AddKey(KeyCode.Space);

            map.Register("MoveForward", InputActionType.Held)
                .AddKey(KeyCode.W);

            map.Register("UseItem", InputActionType.Held)
                .AddMouse(MouseButton.Right);

            map.Register("Debug", InputActionType.DoublePress)
                .AddKey(KeyCode.LeftControl, KeyCode.A);

            map.Get("Jump")!.Triggered += _ => logger.Info("JUMP!");
            map.Get("MoveForward")!.Triggered += _ => logger.Info("Moving Forward");
            map.Get("UseItem")!.Triggered += _ => logger.Info("Item benutzt!");
            map.Get("Debug")!.Triggered += _ => logger.Info("Debug");
        }
    }
}
*/
