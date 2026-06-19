namespace TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Gamepad
{
    /// <summary>
    /// Represents digital gamepad button inputs.
    /// </summary>
    /// <remarks>
    /// Layout follows a standardized Xbox-style controller mapping.
    /// Platform-specific differences are normalized in the Infrastructure Layer.
    ///
    /// Part of the Abstraction Layer (<see cref="Abstractions"/>).
    /// </remarks>
    public enum GamepadButton
    {
        /// <summary>Bottom face button.</summary>
        A,

        /// <summary>Right face button.</summary>
        B,

        /// <summary>Top face button.</summary>
        Y,

        /// <summary>Left face button.</summary>
        X,

        /// <summary>Left shoulder (bumper).</summary>
        LeftBumper,

        /// <summary>Right shoulder (bumper).</summary>
        RightBumper,

        /// <summary>Left trigger (digital threshold).</summary>
        LeftTrigger,

        /// <summary>Right trigger (digital threshold).</summary>
        RightTrigger,

        /// <summary>Left stick press.</summary>
        LeftStick,

        /// <summary>Right stick press.</summary>
        RightStick,

        /// <summary>D-Pad up.</summary>
        DPadUp,

        /// <summary>D-Pad down.</summary>
        DPadDown,

        /// <summary>D-Pad left.</summary>
        DPadLeft,

        /// <summary>D-Pad right.</summary>
        DPadRight,

        /// <summary>Menu / Start button.</summary>
        Start,

        /// <summary>Back / Select button.</summary>
        Back,

        /// <summary>System / Guide button.</summary>
        Guide
    }
}
