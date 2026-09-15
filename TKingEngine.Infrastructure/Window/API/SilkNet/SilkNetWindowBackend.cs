using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Window;

using TKingEngine.Infrastructure.Window.API.SilkNet.Devices;
using TKingEngine.Infrastructure.Window.Backend;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Infrastructure.Window.API.SilkNet
{
    /// <summary>
    ///     🛠️ Provides the Silk.NET implementation of the window backend infrastructure seam.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="SilkNetWindowBackend"/> creates the concrete
    ///         <see cref="SilkNetWindowDevice"/> and exposes it through the engine window
    ///         abstractions defined by <see cref="IWindowBackend"/>.
    ///     </para>
    ///     <para>
    ///         The backend is responsible for connecting the backend-independent window,
    ///         renderer, and graphics configuration to the Silk.NET window device.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindowBackend"/>
    ///         <seealso cref="IWindow"/>
    ///         <seealso cref="IWindowContext"/>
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

        public WindowId       Id            => Window.Id;

        public IWindowContext Context       => WindowContext;

        /// <inheritdoc />
        public IWindowContext WindowContext { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetWindowBackend"/> class
        ///     and creates the underlying Silk.NET window device.
        /// </summary>
        /// <remarks>
        ///     The supplied configuration and logging dependencies are forwarded to the
        ///     <see cref="SilkNetWindowDevice"/> constructor.
        /// </remarks>
        /// <param name="windowConfig">📦 <i>Backend-independent window configuration settings.</i></param>
        /// <param name="rendererConfig">🛠️ <i>Backend-independent renderer configuration settings.</i></param>
        /// <param name="graphicsSettings">📦 <i>Graphics settings required for graphics context configuration.</i></param>
        /// <param name="logger">🖨️ <i>Logging service used by the underlying window device.</i></param>
        public SilkNetWindowBackend(
            WindowId         id,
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

            var device = new SilkNetWindowDevice(
                id,
                windowConfig,
                rendererConfig,
                graphicsSettings,
                logger
            );

            Window        = device;
            WindowContext = device;
        }

        public void Dispose()
        {
            if (Window is IDisposable disposable)
                disposable.Dispose();
        }
    }
}
