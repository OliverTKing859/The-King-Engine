using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Window.Backend.Resolver;

using TKingEngine.Internal.Composition.Service;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Backend.Services
{
    /// <summary>
    ///     🤝 Service contract providing factory functionality for creating window backend resolvers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Exposes higher-level creation entry points so that external modules do not need direct references
    ///         to internal orchestration structures or concrete resolver classes.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindowBackendResolver"/>
    ///         <seealso cref="WindowConfig"/>
    ///         <seealso cref="GraphicsConfig"/>
    ///         <seealso cref="GraphicsSettings"/>
    ///     </para>
    /// </remarks>
    internal interface IWindowBackendServices : IService
    {
        /// <summary>
        ///     🏗️ Builds a fully operational resolver bound to provided runtime configurations.
        /// </summary>
        /// <param name="windowConfig">🪟 <i>Backend-independent window options.</i></param>
        /// <param name="rendererConfig">🖥️ <i>Backend-independent renderer options.</i></param>
        /// <param name="graphicsSettings">📦 <i>Graphics backend configuration options.</i></param>
        /// <param name="logger">🖨️ <i>Logging service instance used for backend diagnostics.</i></param>
        /// <returns>🛠️ <i>A configured window backend resolver ready for invocation.</i></returns>
        IWindowBackendResolver CreateResolver(
            WindowConfig     windowConfig,
            GraphicsConfig   rendererConfig,
            GraphicsSettings graphicsSettings,
            ILogger          logger
        );
    }
}
