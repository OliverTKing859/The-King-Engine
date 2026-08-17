using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.API.Module.Input
{
    public interface IInputMouseState
    {
        Vec2F<double> Position { get; }
        Vec2F<double> MouseDelta { get; }
    }
}
