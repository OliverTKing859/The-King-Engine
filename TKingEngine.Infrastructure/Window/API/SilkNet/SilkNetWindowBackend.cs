using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Window;
using TKingEngine.Infrastructure.Window.API.SilkNet.Devices;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.API.SilkNet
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
        public IWindow        Window        { get; }

        /// <inheritdoc />
        public IWindowContext WindowContext { get; }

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
            WindowConfig     windowConfig,
            GraphicsConfig   rendererConfig,
            GraphicsSettings graphicsSettings,
            ILogger          logger
            )
        {
            var device = new SilkNetWindowDevice(
                windowConfig,
                rendererConfig,
                graphicsSettings,
                logger
            );

            Window        = device;
            WindowContext = device;
        }
    }
}
