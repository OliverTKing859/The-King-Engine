using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;

namespace TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend
{
    /// <summary>
    /// Factory contract for creating a graphics-backend-independent renderer backend.
    /// </summary>
    /// <remarks>
    /// Implementations live exclusively in Infrastructure.
    /// Root and Modules only know this interface — never the concrete backend type.
    /// Exchanging Vulkan for OpenGL or DirectX requires only a new implementation of this factory.
    /// </remarks>
    public interface IRendererBackendFactory
    {
        /// <summary>
        /// Creates and fully wires a renderer backend for the given window surface and configuration.
        /// </summary>
        /// <param name="config">Backend-independent renderer settings.</param>
        /// <param name="windowHandle">Platform-specific native window handle used to create the GPU surface.</param>
        /// <param name="logger">Engine logger passed through to all backend subsystems.</param>
        /// <returns>A fully constructed <see cref="IRendererBackend"/> ready for lifecycle registration.</returns>
        IRendererBackend Create(
            RendererConfig config,
            INativeWindowHandle windowHandle
        );
    }
}
