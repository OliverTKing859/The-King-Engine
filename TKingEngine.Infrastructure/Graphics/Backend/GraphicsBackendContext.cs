using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.API;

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
    ///         Constructed during early composition and passed to <see cref="GraphicsBackendResolver"/>
    ///         to construct renderer backends during the engine activation phase.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="GraphicsBackendResolver"/>
    ///         <seealso cref="IWindow"/>
    ///         <seealso cref="IEventBus"/>
    ///     </para>
    /// </remarks>
    public sealed class GraphicsBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 Native window handle provider resolved after window system initialization.</summary>
        public IWindow   Window   { get; }

        /// <summary>🎆 Engine event bus instance available during runtime activation.</summary>
        public IEventBus EventBus { get; }

        /// <summary>🖨️ Diagnostic logger instance assigned for backend operation tracing.</summary>
        public ILogger   Logger   { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GraphicsBackendContext"/> class.
        /// </summary>
        /// <param name="window">🪟 <i>Native window handle provider instance.</i></param>
        /// <param name="eventBus">🎆 <i>Central engine event bus provider instance.</i></param>
        /// <param name="logger">🖨️ <i>Shared logging service for backend diagnostics.</i></param>
        public GraphicsBackendContext(
            IWindow   window,
            IEventBus eventBus,
            ILogger   logger
            )
        {
            Window   = window;
            EventBus = eventBus;
            Logger   = logger;
        }
    }
}
