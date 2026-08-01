namespace TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad
{
    /// <summary>
    ///     🕹️ Platform-agnostic enumeration of continuous analog gamepad input axes.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines primary thumbstick motion axes and analog triggers.
    ///     </para>
    ///     <para>
    ///         Values are normalized across backends: thumbstick axes operate within the range [-1.0, 1.0], 
    ///         and trigger axes operate within the range [0.0, 1.0].
    ///     </para>
    /// </remarks>
    public enum GamepadAxis
    {
        /// <summary>🕹️ Horizontal displacement axis of the left thumbstick.</summary>
        LeftStickX,
        /// <summary>🕹️ Vertical displacement axis of the left thumbstick.</summary>
        LeftStickY,

        /// <summary>🕹️ Horizontal displacement axis of the right thumbstick.</summary>
        RightStickX,
        /// <summary>🕹️ Vertical displacement axis of the right thumbstick.</summary>
        RightStickY,

        /// <summary>🕹️ Continuous pressure depth axis of the left analog trigger.</summary>
        LeftTrigger,
        /// <summary>🕹️ Continuous pressure depth axis of the right analog trigger.</summary>
        RightTrigger
    }
}
