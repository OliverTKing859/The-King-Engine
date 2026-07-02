using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;

namespace TKingEngine.Infrastructure.Windowing.Backend
{
    /// <summary>
    ///     ⚙️ Entry point for window backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowBackendServices"/> is the single intentional seam
    ///         between <c>TKingEngine.Root</c> and <c>TKingEngine.Infrastructure</c>.
    ///     </para>
    ///
    ///     <para>
    ///         It builds a <see cref="WindowBackendContext"/> from runtime
    ///         dependencies and returns a ready-to-use <see cref="IWindowBackendResolver"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (composition seam boundary).
    ///     </para>
    /// </remarks>
    public sealed class WindowBackendServices :
        IWindowBackendServices
    {

        // ════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindowBackendResolver CreateResolver(
            WindowConfig            windowConfig,
            RendererConfig          rendererConfig,
            GraphicsBackendSettings graphicsSettings,
            ILogger                 logger
            )
        {
            // ═══ Build window execution context
            var windowContext =
                new WindowBackendContext(
                    windowConfig:     windowConfig,
                    rendererConfig:   rendererConfig,
                    graphicsSettings: graphicsSettings,
                    logger:           logger
            );

            // ═══ Create backend resolver bound to the execution context
            IWindowBackendResolver resolver =
                new WindowBackendResolver(
                    windowContext,
                    logger
                );

            return resolver;
        }
    }
}
