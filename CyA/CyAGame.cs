using TKingEngine.Abstractions.Engine.Core.Logger;
using TKingEngine.Abstractions.Game;
using TKingEngine.Abstractions.Input;

namespace CyA
{
    public sealed class CyAGame : IGame
    {
        private IInput input = null!;

        private ILogger logger = null!;

        public CyAGame() { }

        public void Initialize(IGameContext context)
        {
            logger = context.Logger;
            input = context.Input;
            
            logger.Info("CyA Game erfolgreich mit Engine-Logger initialisiert!");
        }

        public void Update(float deltaTime)
        {
            if (input.IsActionPressed("MoveUp"))
            {
                logger.Info("Jump");
            }
        }
    }
}