using TKingEngine.Abstractions.Engine.Core.Logger;
using TKingEngine.Abstractions.Engine.Core.Time;
using TKingEngine.Abstractions.Game;
using TKingEngine.Abstractions.Input;

namespace TKingEngine.Core.Game
{
    public sealed class GameContext : IGameContext
    {
        public ILogger Logger { get; }
        public IInput Input { get; }
        public ITime Time { get; }
        public GameContext(ILogger logger, IInput input, ITime time)
        {
            Logger = logger;
            Input = input;
            Time = time;
        }
    }
}
