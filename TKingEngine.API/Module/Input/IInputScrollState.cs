using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.API.Module.Input
{
    /// <summary>
    ///     🤝 Defines access to the current input scroll state.
    /// </summary>
    public interface IInputScrollState
    {
        /// <summary>🖱️ Current two-dimensional scroll delta accumulated for the active input frame.</summary>
        Vec2F<double> ScrollDelta { get; }
    }
}
