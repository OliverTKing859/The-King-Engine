using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;

namespace TKingEngine.Infrastructure.Windowing.Backend
{
    /// <summary>
    ///     ⚙️ Deferred construction context for initializing a window backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowBackendContext"/> captures all required dependencies
    ///         for window backend creation during the engine Activate phase.
    ///     </para>
    ///
    ///     <para>
    ///         It is forwarded to <c>WindowBackendResolver.Resolve</c> and ensures
    ///         that platform-dependent configuration is only accessed after full
    ///         engine initialization.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> — bridge between core engine
    ///         composition and platform-specific window backends.
    ///     </para>
    /// </remarks>
    public sealed class WindowBackendContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>🪟 Backend-independent window configuration (title, size, fullscreen, etc.).</summary>
        public WindowConfig            WindowConfig { get; }

        /// <summary>🎨 Backend-independent renderer configuration (VSync, MSAA, etc.).</summary>
        public RendererConfig          RendererConfig { get; }

        /// <summary>🖼️ Graphics backend settings forwarded to the window on creation.</summary>
        public GraphicsBackendSettings GraphicsSettings { get; }

        /// <summary>🧠 Shared engine logger for diagnostics and backend tracing.</summary>
        public ILogger                 Logger { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of <see cref="WindowBackendContext"/>.
        /// </summary>
        /// <param name="graphicsSettings">Graphics backend settings for window creation.</param>
        /// <param name="logger">Shared engine logger instance.</param>
        public WindowBackendContext(
            WindowConfig            windowConfig,
            RendererConfig          rendererConfig,
            GraphicsBackendSettings graphicsSettings,
            ILogger                 logger
            )
        {
            WindowConfig     = windowConfig;
            RendererConfig   = rendererConfig;
            GraphicsSettings = graphicsSettings;
            Logger           = logger;
        }
    }
}
