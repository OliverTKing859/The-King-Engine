namespace TKingEngine.Abstractions.Engine.Core.Frame
{
    /// <summary>
    /// Immutable snapshot of engine-level frame state passed through the
    /// frame lifecycle and into backend rendering operations.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="FrameContext"/> is a plain value type with no graphics API
    /// dependencies. It is safe to pass across all engine layers.
    /// </para>
    /// <para>
    /// Layer: <c>TKingEngine.Abstractions</c>.
    /// No graphics, no Vulkan, no platform types.
    /// </para>
    /// </remarks>
    public readonly struct FrameContext
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Monotonically increasing identifier for the current frame.
        /// Starts at <c>1</c> on the first call to
        /// <see cref="IFrameLifecycle.BeginFrame"/>.
        /// </summary>
        public ulong FrameId { get; init; }
        
        /// <summary>
        /// Elapsed render-frame time in seconds since the previous frame.
        /// </summary>
        public float DeltaTime { get; init; }
    }
}
