namespace TKingEngine.Internal.Graphics.Config
{
    /// <summary>
    ///     Immutable backend-independent configuration for graphics presentation behavior.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Passed to graphics backends to configure framework-agnostic rendering parameters
    ///         such as VSync, sample counts, and presentation behavior without coupling to concrete APIs.
    ///     </para>
    /// </remarks>
    public sealed record GraphicsConfig
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Enables or disables vertical synchronization with the display refresh rate.</summary>
        public bool VSync { get; init; } = true;

        // ═══ Future: MSAA sample count, target framerate, HDR, etc.
    }
}
