namespace TKingEngine.Infrastructure.Input.SilkNet.Devices
{
    /// <summary>
    /// Defines configuration flags for enabling or disabling specific input device types
    /// within the Silk.NET input subsystem.
    /// </summary>
    /// <remarks>
    /// This configuration is used by <see cref="SilkNetInputFactory"/> to determine which
    /// physical input devices should be instantiated at engine startup.
    ///
    /// It belongs to the Infrastructure Layer and acts as a lightweight data transfer object
    /// (DTO) for engine-level input composition decisions made inside the Bootstrapper.
    ///
    /// This system is intentionally static and does not handle runtime device changes
    /// (e.g. Hot-Plug), which may be introduced in future engine iterations.
    /// </remarks>
    public sealed class InputDeviceConfig
    {
        // ════════════════════════════════════════════════════════════
        // DEVICE FLAGS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Enables or disables keyboard device creation.
        /// </summary>
        /// <remarks>
        /// When disabled, no <c>KeyboardDevice</c> will be created by the input factory,
        /// and no keyboard events will be registered in the input pipeline.
        /// </remarks>
        public bool EnableKeyboard { get; init; } = true;

        /// <summary>
        /// Enables or disables mouse device creation.
        /// </summary>
        /// <remarks>
        /// When disabled, mouse input will not be available in the engine,
        /// including cursor movement and button events.
        /// </remarks>
        public bool EnableMouse    { get; init; } = true;

        /// <summary>
        /// Enables or disables gamepad device creation.
        /// </summary>
        /// <remarks>
        /// When disabled, no gamepad devices will be instantiated or registered,
        /// and all gamepad-related input will be ignored by the input system.
        /// </remarks>
        public bool EnableGamepad  { get; init; } = true;
    }
}
