using System;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Window.Backend.Context;
using TKingEngine.Infrastructure.Window.Backend.Resolver;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Backend.Services
{
    /// <summary>
    ///     🧷 Creates window backend resolvers from their required runtime dependencies.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 <see cref="WindowBackendServices"/> composes the runtime dependencies required
    ///         by <see cref="WindowBackendResolver"/> into a <see cref="WindowBackendContext"/>
    ///         before creating the resolver.
    ///     </para>
    ///
    ///     <para>
    ///         🧭 The service therefore provides the composition entry point between the supplied
    ///         runtime configurations and the resulting <see cref="IWindowBackendResolver"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindowBackendServices"/>
    ///         <seealso cref="WindowBackendContext"/>
    ///         <seealso cref="WindowBackendResolver"/>
    ///         <seealso cref="IWindowBackendResolver"/>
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
            ArgumentNullException.ThrowIfNull(windowConfig);
            ArgumentNullException.ThrowIfNull(rendererConfig);
            ArgumentNullException.ThrowIfNull(graphicsSettings);
            ArgumentNullException.ThrowIfNull(logger);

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
