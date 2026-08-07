namespace TKingEngine.Abstractions.Core.Frame
{
    /// <summary>
    ///     📋 <b>Immutable frame state container</b> carrying timing and dimension metrics across the execution pipeline.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 Holds a pure, graphics-API-agnostic snapshot created at the beginning of each frame tick by <see cref="IFrameCycle.BeginFrame"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related contracts:</i>
    ///         <see cref="IFrameCycle"/>
    ///     </para>
    /// </remarks>
    public readonly struct FrameContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🕰️ Monotonically increasing unique frame sequence counter.</summary>
        public ulong FrameId { get; init; }
        /// <summary>⌛ Wall-clock elapsed time since the previous frame in seconds.</summary>
        public double DeltaTime { get; init; }

        /// <summary>⏱️ Fixed-step interpolation factor within the normalized range [0, 1].</summary>
        public double Alpha { get; init; }

        /// <summary>🪟 Current framebuffer width in pixels (0 when minimized).</summary>
        public uint Width { get; init; }
        /// <summary>🪟 Current framebuffer height in pixels (0 when minimized).</summary>
        public uint Height { get; init; }
    }
}
