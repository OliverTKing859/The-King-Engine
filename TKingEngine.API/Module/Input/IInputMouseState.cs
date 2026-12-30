using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.API.Module.Input
{
    /// <summary>
    ///     🤝 Defines the read-only mouse state exposed by the input system,
    ///     including the current cursor position and accumulated mouse movement delta.
    /// </summary>
    public interface IInputMouseState
    {
        /// <summary>🖱️ Gets the current mouse position.</summary>
        Vec2F<double> Position { get; }

        /// <summary>🖱️ Gets the current mouse movement delta.</summary>
        Vec2F<double> MouseDelta { get; }
    }
}
