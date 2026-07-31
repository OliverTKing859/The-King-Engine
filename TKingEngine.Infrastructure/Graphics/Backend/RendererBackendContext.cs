using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     🧱 Deferred dependency container holding runtime services required for renderer backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Captures runtime dependencies that become available after the window system has been initialized.
    ///         This ensures that hardware handles and event systems are accessed safely after full initialization.
    ///     </para>
    ///     <para>
    ///         ⚙️ <i>Lifecycle role:</i>
    ///         Constructed during early composition and passed to <see cref="RendererBackendResolver"/>
    ///         to construct renderer backends during the engine activation phase.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="RendererBackendResolver"/>
    ///         <seealso cref="INativeWindowHandle"/>
    ///         <seealso cref="IEventBus"/>
    ///     </para>
    /// </remarks>
    public sealed class RendererBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 Native window handle provider resolved after window system initialization.</summary>
        public INativeWindowHandle WindowHandle { get; }

        /// <summary>🎆 Engine event bus instance available during runtime activation.</summary>
        public IEventBus           EventBus { get; }

        /// <summary>🖨️ Diagnostic logger instance assigned for backend operation tracing.</summary>
        public ILogger             Logger { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="RendererBackendContext"/> class.
        /// </summary>
        /// <param name="windowHandle">🪟 <i>Native window handle provider instance.</i></param>
        /// <param name="eventBus">🎆 <i>Central engine event bus provider instance.</i></param>
        /// <param name="logger">🖨️ <i>Shared logging service for backend diagnostics.</i></param>
        public RendererBackendContext(
            INativeWindowHandle windowHandle,
            IEventBus           eventBus,
            ILogger             logger
            )
        {
            WindowHandle = windowHandle;
            EventBus     = eventBus;
            Logger       = logger;
        }
    }
}
