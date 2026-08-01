using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;

namespace TKingEngine.Infrastructure.Windowing.Backend
{
    /// <summary>
    ///     🧷 Composition service producing window backend resolvers from runtime dependencies.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowBackendServices"/> acts as the composition gateway for window backend instantiation,
    ///         encapsulating runtime dependencies into a deferred construction context.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindowBackendServices"/>
    ///         <seealso cref="WindowBackendContext"/>
    ///         <seealso cref="WindowBackendResolver"/>
    ///     </para>
    /// </remarks>
    public sealed class WindowBackendServices : IWindowBackendServices
    {

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════════════════════════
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
