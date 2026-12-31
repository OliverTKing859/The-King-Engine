namespace TKingEngine.Neutral.Graphics.Device
{
    /// <summary>
    ///     Describes the physical or logical graphics adapter selected for the active graphics device.
    /// </summary>
    public sealed record GraphicsAdapter
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     The human-readable name of the graphics adapter as reported by the backend.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        ///     The vendor identifier for the hardware manufacturer.
        ///     Defaults to <see cref="GraphicsVendorId.Unknown"/> when vendor information is unavailable.
        /// </summary>
        public GraphicsVendorId VendorId { get; init; } = GraphicsVendorId.Unknown;

        /// <summary>
        ///     Whether the adapter represents a software or virtual renderer rather than physical GPU hardware.
        /// </summary>
        public bool IsSoftwareAdapter { get; init; }
    }
}
