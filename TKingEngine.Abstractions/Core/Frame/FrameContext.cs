namespace TKingEngine.Abstractions.Core.Frame
{
    /// <summary>
    ///     Immutable per-frame snapshot produced by <see cref="IFrameLifecycle.BeginFrame"/>
    ///     and forwarded through the entire rendering pipeline.
    ///     Contains no graphics-API types.
    /// </summary>
    public sealed class FrameContext
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>Monotonically increasing frame counter (1-based).</summary>
        public ulong FrameId { get; init; }

        /// <summary>Wall-clock time elapsed since the previous frame, in seconds.</summary>
        public float DeltaTime { get; init; }

        /// <summary>Fixed-step interpolation factor in [0, 1].</summary>
        public float Alpha { get; init; }


        /// <summary>
        ///     Current framebuffer width in pixels.
        ///     0 while the window is minimized or before the first resize event.
        ///     The backend reads the authoritative size from the swapchain directly.
        /// </summary>
        public uint Width { get; init; }

        /// <summary>Current framebuffer height in pixels. See <see cref="Width"/>.</summary>
        public uint Height { get; init; }
    }
}
