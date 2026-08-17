using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Infrastructure.Window.Backend.Resolver;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Backend.Context
{
    /// <summary>
    ///     📒 Context container holding deferred runtime dependencies required for window backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowBackendContext"/> captures all runtime dependencies
    ///         required for window backend construction during the engine activation phase.
    ///     </para>
    ///
    ///     <para>
    ///         It is passed to <see cref="WindowBackendResolver"/> to defer concrete platform initialization
    ///         until all engine infrastructure subsystems are fully initialized.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="WindowConfig"/>
    ///         <seealso cref="RendererConfig"/>
    ///         <seealso cref="Internal.Graphics.Settings.GraphicsSettings"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    internal sealed class WindowBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 <i>Backend-independent window configuration settings.</i></summary>
        public WindowConfig     WindowConfig { get; }

        /// <summary>🖥️ <i>Backend-independent renderer configuration settings.</i></summary>
        public GraphicsConfig   RendererConfig { get; }

        /// <summary>📦 <i>Graphics backend settings used during backend construction.</i></summary>
        public GraphicsSettings GraphicsSettings { get; }

        /// <summary>🖨️ <i>Shared engine logger for backend diagnostics.</i></summary>
        public ILogger          Logger { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowBackendContext"/> class with initialization dependencies.
        /// </summary>
        /// <param name="windowConfig">🪟 <i>Backend-independent window configuration.</i></param>
        /// <param name="rendererConfig">🖥️ <i>Backend-independent renderer configuration.</i></param>
        /// <param name="graphicsSettings">📦 <i>Graphics settings passed down to window creation.</i></param>
        /// <param name="logger">🖨️ <i>Logging service instance used for backend diagnostics.</i></param>
        public WindowBackendContext(
            WindowConfig            windowConfig,
            GraphicsConfig          rendererConfig,
            GraphicsSettings graphicsSettings,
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
