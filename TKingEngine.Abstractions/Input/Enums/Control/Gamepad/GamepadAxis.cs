namespace TKingEngine.Abstractions.Input.Enums.Control.Gamepad
{
    /// <summary>
    /// Represents analog gamepad input axes.
    /// </summary>
    /// <remarks>
    /// Axis values are typically normalized to the range [-1, 1] for sticks
    /// and [0, 1] for triggers.
    ///
    /// Part of the Abstraction Layer (<see cref="TKingEngine.Abstractions"/>).
    /// </remarks>
    public enum GamepadAxis
    {
        /// <summary>Left stick horizontal axis.</summary>
        LeftStickX,

        /// <summary>Left stick vertical axis.</summary>
        LeftStickY,

        /// <summary>Right stick horizontal axis.</summary>
        RightStickX,

        /// <summary>Right stick vertical axis.</summary>
        RightStickY,

        /// <summary>Left trigger analog axis.</summary>
        LeftTrigger,

        /// <summary>Right trigger analog axis.</summary>
        RightTrigger
    }
}
