namespace TKingEngine.Graphics.Device
{
    /// <summary>
    ///     Describes the backend-neutral GPU capabilities exposed by the active graphics device.
    /// </summary>
    internal sealed record class GraphicsCapabilities
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool SupportsGraphics        { get; init; }

        public bool SupportsPresentation    { get; init; }

        public bool SupportsResourceBinding { get; init; }

        public bool SupportsPipelines       { get; init; }

        public bool SupportsCommandEncoding { get; init; }
    }
}
