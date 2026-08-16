using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.API.Input.Mouse
{
    public interface IInputScrollState
    {
        Vec2F<double> ScrollDelta { get; }
    }
}
