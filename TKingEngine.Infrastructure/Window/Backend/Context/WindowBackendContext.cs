using System;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Window.Backend.Resolver;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Backend.Context
{
    /// <summary>
    ///     📒 Provides the runtime dependencies required for window backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 <see cref="WindowBackendContext"/> groups the configuration, graphics settings,
    ///         and logging service required during window backend construction.
    ///     </para>
    ///
    ///     <para>
    ///         ⏳ The context is provided to <see cref="WindowBackendResolver"/> so that
    ///         backend construction can be performed with the required runtime dependencies
    ///         once the corresponding engine infrastructure is available.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="WindowConfig"/>
    ///         <seealso cref="GraphicsConfig"/>
    ///         <seealso cref="GraphicsSettings"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    internal sealed class WindowBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 Gets the backend-independent window configuration.</summary>
        public WindowConfig     WindowConfig { get; }

        /// <summary>🖥️ Gets the backend-independent graphics renderer configuration.</summary>
        public GraphicsConfig   RendererConfig { get; }

        /// <summary>📦 Gets the graphics settings used during window backend construction.</summary>
        public GraphicsSettings GraphicsSettings { get; }

        /// <summary>🖨️ Gets the shared engine logger used for backend diagnostics.</summary>
        public ILogger          Logger { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowBackendContext"/> class.
        /// </summary>
        /// <param name="windowConfig">🪟 Backend-independent window configuration.</param>
        /// <param name="rendererConfig">🖥️ Backend-independent graphics renderer configuration.</param>
        /// <param name="graphicsSettings">📦 Graphics settings used during window backend construction.</param>
        /// <param name="logger">🖨️ Shared engine logger used for backend diagnostics.</param>
        public WindowBackendContext(
            WindowConfig     windowConfig,
            GraphicsConfig   rendererConfig,
            GraphicsSettings graphicsSettings,
            ILogger          logger
            )
        {
            ArgumentNullException.ThrowIfNull(windowConfig);
            ArgumentNullException.ThrowIfNull(rendererConfig);
            ArgumentNullException.ThrowIfNull(graphicsSettings);
            ArgumentNullException.ThrowIfNull(logger);

            WindowConfig     = windowConfig;
            RendererConfig   = rendererConfig;
            GraphicsSettings = graphicsSettings;
            Logger           = logger;
        }
    }
}
