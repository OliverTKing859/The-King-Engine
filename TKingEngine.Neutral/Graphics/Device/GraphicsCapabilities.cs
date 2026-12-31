namespace TKingEngine.Neutral.Graphics.Device
{
    /// <summary>
    ///     Immutable descriptor of the active GPU device's hardware limits and enabled features.
    /// </summary>
    /// <remarks>
    ///     Populated from real Vulkan queries during device creation and fixed for the device lifetime.
    ///     <see cref="Limits"/> reflects values from <c>VkPhysicalDeviceLimits</c>.
    ///     <see cref="Features"/> reflects optional features actually enabled on the logical device.
    /// </remarks>
    public sealed record class GraphicsCapabilities
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Hardware limits queried from the selected physical device.</summary>
        public GraphicsDeviceLimits   Limits   { get; init; } = new();

        /// <summary>Optional GPU features enabled on the logical device.</summary>
        public GraphicsFeatureSupport Features { get; init; } = new();

        /// <summary>Transfer and upload capabilities of the active backend.</summary>
        public GraphicsTransferCapabilities Transfer { get; init; } = new();
    }
}
