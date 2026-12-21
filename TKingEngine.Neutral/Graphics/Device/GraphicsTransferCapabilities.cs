namespace TKingEngine.Neutral.Graphics.Device
{
    /// <summary>
    ///     Immutable descriptor of the active GPU device's transfer capabilities.
    /// </summary>
    /// <remarks>
    ///     Populated during device creation and fixed for the device lifetime.
    ///     Values reflect what the backend can support, not what the engine currently uses.
    /// </remarks>
    public sealed record class GraphicsTransferCapabilities
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Whether the device exposes a queue family dedicated exclusively to transfer operations.
        ///     A dedicated transfer queue can execute uploads concurrently with rendering on the graphics queue.
        /// </summary>
        public bool HasDedicatedTransferQueue     { get; init; }

        /// <summary>
        ///     Whether the backend supports non-blocking transfer submission via
        ///     <see cref="Transfer.GraphicsTransferBatch"/>.
        ///     When <see langword="false"/>, <see cref="Transfer.GraphicsTransferBatch.Submit"/>
        ///     may block the CPU until all transfers complete.
        /// </summary>
        public bool SupportsAsynchronousTransfers { get; init; }
    }
}
