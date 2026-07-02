namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config
{
    /// <summary>
    ///     ⚙️ Backend-independent renderer configuration.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Passed to <see cref="IRendererBackendResolver.Resolve"/>
    ///         to configure backend rendering behavior.
    ///     </para>
    ///
    ///     <para>
    ///         Contains platform-agnostic settings such as VSync, MSAA,
    ///         and target resolution.
    ///     </para>
    ///
    ///     <para>
    ///         No Vulkan / OpenGL types may appear here.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public sealed record RendererConfig
    {
        /// <summary>🔄 Whether vertical sync (VSync) is enabled.</summary>
        public bool VSync { get; init; } = true;

        // Future: MSAA sample count, target framerate, HDR, etc.
    }
}
