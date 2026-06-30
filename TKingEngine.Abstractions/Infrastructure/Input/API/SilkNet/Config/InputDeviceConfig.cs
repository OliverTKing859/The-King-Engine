namespace TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Config
{
    /// <summary>
    ///     ⚙️ Configuration flags controlling which physical input devices
    ///     are enabled inside the Silk.NET input subsystem.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This configuration is consumed by <see cref="SilkNetInputFactory"/> during
    ///         engine bootstrap to determine which input devices should be instantiated.
    ///     </para>
    ///
    ///     <para>
    ///         It acts as a lightweight DTO within the Infrastructure Layer and is used
    ///         exclusively for engine startup composition decisions.
    ///     </para>
    ///
    ///     <para>
    ///         The system is intentionally static at runtime. Hot-plug or dynamic device
    ///         management is not supported yet but may be introduced in future iterations.
    ///     </para>
    /// </remarks>
    public sealed class InputDeviceConfig
    {
        // ════════════════════════════════════════════════════════════
        // DEVICE FLAGS
        // ════════════════════════════════════════════════════════════
        /// <summary>⌨️ Enables or disables keyboard device creation.</summary>
        /// <remarks>
        ///     When disabled, no keyboard device is instantiated and
        ///     keyboard events will not be registered in the input pipeline.
        /// </remarks>
        public bool EnableKeyboard { get; init; } = true;

        /// <summary>🖱️ Enables or disables mouse device creation.</summary>
        /// <remarks>
        ///     When disabled, mouse input including movement and button events
        ///     will not be available inside the engine.
        /// </remarks>
        public bool EnableMouse    { get; init; } = true;

        /// <summary>🎮 Enables or disables gamepad device creation.</summary>
        /// <remarks>
        ///     When disabled, no gamepad devices are instantiated and all
        ///     gamepad input is ignored by the input system.
        /// </remarks>
        public bool EnableGamepad  { get; init; } = true;
    }
}
