using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.API.Module.Input
{
    public interface IInputScrollState
    {
        Vec2F<double> ScrollDelta { get; }
    }
}
