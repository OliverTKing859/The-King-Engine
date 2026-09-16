namespace TKingEngine.Internal.Input.Backend.Config
{
    /// <summary>
    ///     📦 Configuration container specifying physical input device creation flags during subsystem boot.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as a lightweight startup options object within the infrastructure layer to govern
    ///         which physical hardware handlers are instantiated during engine bootstrapping.
    ///     </para>
    /// </remarks>
    internal sealed class InputConfig
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE FLAGS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Controls instantiation and event routing for physical keyboard devices.</summary>
        public bool EnableKeyboard { get; init; } = true;
        /// <summary>🖱️ Controls instantiation and event routing for physical mouse devices.</summary>
        public bool EnableMouse    { get; init; } = true;
        /// <summary>🎮 Controls instantiation and event routing for connected gamepads and controllers.</summary>
        public bool EnableGamepad  { get; init; } = false;
    }
}
