using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;
using TKingEngine.Abstractions.Module.Window.API;
using TKingEngine.Abstractions.Module.Window.InputContext;
using TKingEngine.Infrastructure.Windowing.API.SilkNet.Window;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet
{
    /// <summary>
    ///     🛠️ Silk.NET concrete window backend implementation providing windowing infrastructure.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the primary infrastructure bridge between the engine's abstract windowing layer
    ///         and the concrete Silk.NET framework library.
    ///     </para>
    ///     <para>
    ///         This class is the single seam allowed to directly instantiate and expose
    ///         the underlying Silk.NET window device instance.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IWindowBackend"/>
    ///         <seealso cref="IWindow"/>
    ///         <seealso cref="SilkNetWindowDevice"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetWindowBackend : IWindowBackend
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindow Window { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetWindowBackend"/> class
        ///     and instantiates the underlying Silk.NET window device.
        /// </summary>
        /// <remarks>
        ///     Creates the concrete <see cref="SilkNetWindowDevice"/> instance and forwards
        ///     all backend-independent configuration objects to its constructor.
        /// </remarks>
        /// <param name="windowConfig">📦 <i>Backend-independent window configuration settings.</i></param>
        /// <param name="rendererConfig">🛠️ <i>Backend-independent renderer configuration settings.</i></param>
        /// <param name="graphicsSettings">📦 <i>Graphics backend settings required for surface creation.</i></param>
        /// <param name="logger">🖨️ <i>Diagnostic logging service instance.</i></param>
        public SilkNetWindowBackend(
            WindowConfig            windowConfig,
            RendererConfig          rendererConfig,
            GraphicsBackendSettings graphicsSettings,
            ILogger                 logger
            )
        {
            Window = new SilkNetWindowDevice(
                windowConfig,
                rendererConfig,
                graphicsSettings,
                logger
            );
        }
    }
}
