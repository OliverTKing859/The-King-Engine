using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;

namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend
{
    /// <summary>
    ///     ⚙️ Entry-point abstraction for window backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The window module interacts only with this abstraction.
    ///         Internal types such as <see cref="WindowBackendContext"/> and
    ///         <see cref="WindowBackendResolver"/> are never referenced
    ///         by higher-level modules.
    ///     </para>
    /// </remarks>
    public interface IWindowBackendServices
    {
        /// <summary>
        ///     🧠 Creates a fully initialized window backend resolver
        ///     using the provided runtime dependencies.
        /// </summary>
        /// <param name="windowConfig">
        ///     Backend-independent window configuration (title, size, fullscreen, etc.).
        /// </param>
        /// <param name="rendererConfig">
        ///     Backend-independent renderer configuration (VSync, MSAA, etc.).
        /// </param>
        /// <param name="graphicsSettings">
        ///     Graphics backend settings forwarded to the window on creation
        ///     (e.g. Vulkan surface requirements).
        /// </param>
        /// <param name="logger">
        ///     Logger used for initialization and backend diagnostics.
        /// </param>
        /// <returns>
        ///     Fully constructed window backend resolver instance.
        /// </returns>
        IWindowBackendResolver CreateResolver(
            WindowConfig            windowConfig,
            RendererConfig          rendererConfig,
            GraphicsBackendSettings graphicsSettings,
            ILogger                 logger
        );
    }
}
