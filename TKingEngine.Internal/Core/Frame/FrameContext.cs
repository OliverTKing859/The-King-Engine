namespace TKingEngine.Internal.Core.Frame
{
    /// <summary>
    ///     📦 <b>Immutable frame state snapshot</b> containing timing,
    ///     interpolation, and framebuffer information for the current render frame.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides the render pipeline with a consistent view of the current
    ///         frame state without exposing the underlying timing or window systems.
    ///     </para>
    ///
    ///     <para>
    ///         The snapshot contains the sequential frame identifier, elapsed frame
    ///         time, fixed-step interpolation factor, and current framebuffer dimensions.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="TKingEngine.Core.Loop.EngineLoop"/>
    ///         <seealso cref="TKingEngine.Core.Lifecycle.EngineLifecycle"/>
    ///     </para>
    /// </remarks>
    public readonly struct FrameContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🕰️ Monotonically increasing identifier of the current frame.</summary>
        public ulong FrameId { get; init; }
        /// <summary>⌛ Elapsed time in seconds since the previous frame.</summary>
        public double DeltaTime { get; init; }

        /// <summary>⏱️ Normalized interpolation factor representing the remaining fixed-step fraction.</summary>
        public double Alpha { get; init; }

        /// <summary>
        ///     🪟 <i>Current framebuffer width in pixels.</i>
        /// </summary>
        /// <remarks>
        ///     A value of <c>0</c> indicates that the framebuffer currently has no drawable width.
        /// </remarks>
        public uint Width { get; init; }
        /// <summary>
        ///     🪟 <i>Current framebuffer height in pixels.</i>
        /// </summary>
        /// <remarks>
        ///     A value of <c>0</c> indicates that the framebuffer currently has no drawable height.
        /// </remarks>
        public uint Height { get; init; }
    }
}
