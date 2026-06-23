using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Window.Handle;

namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     Creates a fully wired <see cref="IRendererBackend"/> for a specific graphics API.
    ///     Implementations live in <c>TKingEngine.Infrastructure</c>.
    /// </summary>
    /// <remarks>
    ///     All construction-time context (event bus, logger, registries) is captured
    ///     at factory construction time. <see cref="Create"/> exposes a minimal two-parameter
    ///     API to callers.
    ///
    ///     Layer: TKingEngine.Abstractions
    /// </remarks>
    public interface IRendererBackendFactory
    {
        /// <summary>
        ///     Constructs and returns a ready-to-initialize backend.
        ///     No GPU resources are allocated here.
        /// </summary>
        /// <param name="settings">
        ///     Active backend settings (e.g. <c>VulkanSettings</c>).
        ///     The concrete type selects API-specific configuration.
        /// </param>
        /// <param name="windowHandle">Platform-specific native window handle.</param>
        IRendererBackend Create(
            GraphicsBackendSettings settings,
            INativeWindowHandle     windowHandle
        );
    }
}
