using TKingEngine.Abstractions.Engine.Core.Logger;
using TKingEngine.Abstractions.Engine.Core.Time;
using TKingEngine.Abstractions.Input;

namespace TKingEngine.Abstractions.Game
{
    public interface IGameContext
    {
        IInput Input { get; }
        ITime Time { get; }
        ILogger Logger { get; }

        // later:
        // IRenderer Renderer { get; }
        // IWorld World { get; }
    }
}
