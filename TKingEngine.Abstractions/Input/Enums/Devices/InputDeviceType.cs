namespace TKingEngine.Abstractions.Input.Enums.Devices
{
    /// <summary>
    /// Identifies the type of input device.
    /// </summary>
    /// <remarks>
    /// Used by <see cref="Input.Composition.Analyzer.InputToken"/> to distinguish
    /// between different input sources.
    ///
    /// Part of the Abstraction Layer (<see cref="TKingEngine.Abstractions"/>).
    /// </remarks>
    public enum InputDeviceType
    {
        /// <summary>Keyboard device.</summary>
        Keyboard,

        /// <summary>Mouse device.</summary>
        Mouse,

        /// <summary>Gamepad device.</summary>
        Gamepad
    }
}