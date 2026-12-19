using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.Backend.Context;
using TKingEngine.Infrastructure.Graphics.Backend.Resolver;
using TKingEngine.Infrastructure.Graphics.Backend.Services;
using TKingEngine.Infrastructure.Graphics.Backend.Resolver;
using TKingEngine.Neutral.Graphics.Presentation;

using TKingEngine.Internal.Graphics.Config;

namespace TKingEngine.Infrastructure.Graphics.Backend.Services
{
    /// <summary>
    ///     🧵 Concrete infrastructure service responsible for creating graphics backend resolver instances
    ///     and assembling their required construction context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏗️ Acts as an infrastructure-layer entry point that combines the supplied
    ///         runtime dependencies into a <see cref="GraphicsBackendContext"/> before creating
    ///         the corresponding <see cref="GraphicsBackendResolver"/>.
    ///     </para>
    ///
    ///     <para>
    ///         The service encapsulates the construction of the internal backend context and
    ///         resolver, keeping their dependency assembly within the infrastructure layer.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IGraphicsBackendServices"/>
    ///         <seealso cref="GraphicsBackendContext"/>
    ///         <seealso cref="GraphicsBackendResolver"/>
    ///     </para>
    /// </remarks>
    public sealed class GraphicsBackendServices : IGraphicsBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🧵 Creates the internal <see cref="GraphicsBackendContext"/> from the supplied
        ///     runtime dependencies and uses it to construct a <see cref="GraphicsBackendResolver"/>.
        /// </remarks>
        /// <param name="surface">🪟 <i>Native graphics surface information supplied to the backend construction context.</i></param>
        /// <param name="config">⚙️ <i>Graphics configuration supplied to the backend construction context.</i></param>
        /// <param name="logger">🖨️ <i>Shared logger supplied to the backend construction context and resolver.</i></param>
        /// <returns>🛠️ <i>A new <see cref="IGraphicsBackendResolver"/> configured with the created backend context.</i></returns>
        public IGraphicsBackendResolver CreateResolver(
            PresentationDescription surface,
            GraphicsConfig          config,
            ILogger                 logger
            )
        {
            // ═══ Build the graphics execution context
            var graphicsContext = new GraphicsBackendContext(
                surface,
                config
            );

            // ═══ Create the backend resolver bound to the execution context
            return new GraphicsBackendResolver(logger, graphicsContext);
        }
    }
}
