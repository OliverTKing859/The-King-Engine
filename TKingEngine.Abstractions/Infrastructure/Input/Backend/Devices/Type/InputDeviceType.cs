namespace TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type
{
    /// <summary>
    ///     ⚙️ Categorizes hardware input device types within the engine architecture.
    /// </summary>
    /// <remarks>
    ///     Used by input structures like <see cref="Composition.InputToken"/> to classify incoming signal sources.
    /// </remarks>
    public enum InputDeviceType
    {
        /// <summary>⌨️ Physical keyboard input device.</summary>
        Keyboard,
        /// <summary>🖱️ Mouse pointing and button device.</summary>
        Mouse,
        /// <summary>🎮 Gamepad or controller device.</summary>
        Gamepad
    }
}