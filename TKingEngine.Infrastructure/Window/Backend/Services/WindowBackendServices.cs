using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Infrastructure.Window.Backend.Context;
using TKingEngine.Infrastructure.Window.Backend.Resolver;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Backend.Services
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
    internal sealed class WindowBackendServices : IWindowBackendServices
    {

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindowBackendResolver CreateResolver(
            WindowConfig     windowConfig,
            GraphicsConfig   rendererConfig,
            GraphicsSettings graphicsSettings,
            ILogger          logger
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
