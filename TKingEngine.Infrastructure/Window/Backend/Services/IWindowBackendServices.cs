using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Window.Backend.Resolver;

using TKingEngine.Internal.Composition.Service;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Backend.Services
{
    /// <summary>
    ///     🤝 Defines the service contract for creating window backend resolvers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 Provides a service-level creation entry point for constructing
    ///         <see cref="IWindowBackendResolver"/> instances from the required runtime dependencies.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IService"/>
    ///         <seealso cref="IWindowBackendResolver"/>
    ///         <seealso cref="WindowConfig"/>
    ///         <seealso cref="GraphicsConfig"/>
    ///         <seealso cref="GraphicsSettings"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    internal interface IWindowBackendServices : IService
    {
        /// <summary>
        ///     🏗️ Creates a window backend resolver configured with the provided runtime dependencies.
        /// </summary>
        /// <param name="windowConfig">🪟 Backend-independent window configuration.</param>
        /// <param name="rendererConfig">🖥️ Backend-independent renderer configuration.</param>
        /// <param name="graphicsSettings">📦 Graphics settings used during backend construction.</param>
        /// <param name="logger">🖨️ Logger used by the created backend resolver and its construction context.</param>
        /// <returns>
        ///     🛠️ A window backend resolver configured with the supplied runtime dependencies.
        /// </returns>
        IWindowBackendResolver CreateResolver(
            WindowConfig     windowConfig,
            GraphicsConfig   rendererConfig,
            GraphicsSettings graphicsSettings,
            ILogger          logger
        );
    }
}
