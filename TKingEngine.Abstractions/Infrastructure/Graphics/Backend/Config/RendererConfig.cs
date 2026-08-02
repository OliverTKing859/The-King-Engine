namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config
{
    /// <summary>
    ///     📋 Immutable backend-independent configuration record for graphic rendering behavior.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Passed to backend resolvers to configure framework-agnostic rendering parameters
    ///         such as VSync, sample counts, and presentation behavior without coupling to concrete APIs.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="TKingEngine.Abstractions.Infrastructure.Graphics.Backend.IRendererBackend"/>
    ///     </para>
    /// </remarks>
    public sealed record RendererConfig
    {
        /// <summary>🔼 Enables or disables vertical synchronization with the display refresh rate.</summary>
        public bool VSync { get; init; } = true;

        // Future: MSAA sample count, target framerate, HDR, etc.
    }
}
