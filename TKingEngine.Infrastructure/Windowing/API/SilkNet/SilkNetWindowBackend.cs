using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window;
using TKingEngine.Infrastructure.Windowing.API.SilkNet.Window;
using TKingEngine.Infrastructure.Windowing.Backend;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet
{
    /// <summary>
    ///     ⚙️ Silk.NET window backend implementation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This is the ONLY class allowed to directly reference
    ///         <c>SilkNetWindow</c> and Silk.NET windowing types.
    ///     </para>
    ///
    ///     <para>
    ///         <see cref="WindowBackendResolver"/> constructs this backend
    ///         directly — no factory layer in between.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (Silk.NET seam).
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetWindowBackend :
        IWindowBackend
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindow Window { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Constructs the Silk.NET window backend.
        /// </summary>
        /// <param name="windowConfig">
        ///     Backend-independent window configuration (title, size, fullscreen, etc.).
        /// </param>
        /// <param name="rendererConfig">
        ///     Backend-independent renderer configuration (VSync, MSAA, etc.).
        /// </param>
        /// <param name="graphicsSettings">
        ///     Graphics backend settings forwarded to the Silk.NET window
        ///     (e.g. Vulkan surface requirements).
        /// </param>
        /// <param name="logger">Shared engine logger for diagnostics.</param>
        public SilkNetWindowBackend(
            WindowConfig            windowConfig,
            RendererConfig          rendererConfig,
            GraphicsBackendSettings graphicsSettings,
            ILogger                 logger
            )
        {
            Window = new WindowDevice(
                windowConfig,
                rendererConfig,
                graphicsSettings,
                logger
            );
        }
    }
}
