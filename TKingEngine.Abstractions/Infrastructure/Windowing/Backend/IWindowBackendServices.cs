using TKingEngine.Abstractions.Composition;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;

namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend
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
    ///         <seealso cref="GraphicsBackendSettings"/>
    ///     </para>
    /// </remarks>
    public interface IWindowBackendServices : IService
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
            WindowConfig            windowConfig,
            GraphicsConfig          rendererConfig,
            GraphicsBackendSettings graphicsSettings,
            ILogger                 logger
        );
    }
}
