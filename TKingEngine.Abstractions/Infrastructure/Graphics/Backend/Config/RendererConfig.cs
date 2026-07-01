namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config
{
    public sealed record RendererConfig
    {
        /// <summary>
        ///     Backend-independent configuration passed to
        ///     <see cref="IRendererBackendResolver.Resolve"/>.
        /// </summary>
        /// <remarks>
        ///     Extend this record with resolution, vsync, MSAA, etc. as needed.
        ///     No Vulkan / OpenGL types may appear here.
        /// </remarks>
        // Future: Width, Height, VSync, SampleCount, …
    }
}
