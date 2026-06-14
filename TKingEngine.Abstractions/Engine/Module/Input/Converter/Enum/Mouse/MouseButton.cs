namespace TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Mouse
{
    /// <summary>
    /// Represents mouse button identifiers.
    /// </summary>
    /// <remarks>
    /// This enumeration defines standard mouse buttons supported by the engine.
    /// Additional buttons (e.g. Button4, Button5) typically correspond to side buttons.
    ///
    /// Part of the Abstraction Layer (<see cref="Abstractions"/>).
    /// </remarks>
    public enum MouseButton
    {
        /// <summary>Primary (left) mouse button.</summary>
        Left,

        /// <summary>Secondary (right) mouse button.</summary>
        Right,

        /// <summary>Middle mouse button (usually scroll wheel click).</summary>
        Middle,

        /// <summary>Additional mouse button (typically side button).</summary>
        Button4,

        /// <summary>Additional mouse button (typically side button).</summary>
        Button5
    }
}
