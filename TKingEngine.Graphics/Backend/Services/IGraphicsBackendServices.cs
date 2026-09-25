using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Graphics.Backend.Resolver;
using TKingEngine.Graphics.Presentation;

using TKingEngine.Internal.Graphics.Config;

namespace TKingEngine.Graphics.Backend.Services
{
    /// <summary>
    ///     🤝 Factory service interface for composing graphics backend context parameters
    ///     and constructing resolvers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides an entry-point abstraction allowing higher-level modules to initialize
    ///         graphics backend resolution systems without binding directly to concrete context
    ///         construction types.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IGraphicsBackendResolver"/>
    ///         <seealso cref="PresentationDescription"/>
    ///         <seealso cref="GraphicsConfig"/>
    ///     </para>
    /// </remarks>
    internal interface IGraphicsBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Constructs a new <see cref="IGraphicsBackendResolver"/> bound to an initialized execution context.
        /// </summary>
        /// <param name="surface">🪟 <i>Native graphics surface information for the backend construction context.</i></param>
        /// <param name="config">⚙️ <i>Graphics configuration for the backend construction context.</i></param>
        /// <param name="logger">🖨️ <i>Central diagnostic logging service provider.</i></param>
        /// <returns>Fully initialized <see cref="IGraphicsBackendResolver"/> instance ready for backend resolution.</returns>
        IGraphicsBackendResolver CreateResolver(
            PresentationDescription surface,
            GraphicsConfig          config,
            ILogger                 logger
        );
    }
}
