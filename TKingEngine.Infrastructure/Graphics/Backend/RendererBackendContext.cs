using System;
using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     ⚙️ Deferred construction context for initializing a renderer backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="RendererBackendContext"/> captures all required dependencies
    ///         for renderer backend creation during the engine Activate phase.
    ///     </para>
    ///
    ///     <para>
    ///         It is forwarded to <c>RendererBackendResolver.Resolve</c> and ensures that
    ///         platform-dependent resources are only accessed after full engine initialization.
    ///     </para>
    ///
    ///     <para>
    ///         The window handle and event bus are provided via deferred delegates
    ///         because they are not valid until the window system has completed loading.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> — bridge between core engine
    ///         composition and platform-specific rendering backends.
    ///     </para>
    /// </remarks>
    public sealed class RendererBackendContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>🪟 Deferred native window handle provider (resolved after window initialization).</summary>
        public Func<INativeWindowHandle> WindowHandleProvider { get; }

        /// <summary>📡 Deferred event bus provider (available after engine activation).</summary>
        public Func<IEventBus> EventBusProvider { get; }

        /// <summary>🧠 Shared engine logger for diagnostics and backend tracing.</summary>
        public ILogger Logger { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of <see cref="RendererBackendContext"/>.
        /// </summary>
        /// <param name="windowHandleProvider">Deferred provider for native window handle.</param>
        /// <param name="eventBusProvider">Deferred provider for engine event bus.</param>
        /// <param name="logger">Shared engine logger instance.</param>
        public RendererBackendContext(
            Func<INativeWindowHandle> windowHandleProvider,
            Func<IEventBus>           eventBusProvider,
            ILogger                   logger
            )
        {
            WindowHandleProvider = windowHandleProvider;
            EventBusProvider     = eventBusProvider;
            Logger               = logger;
        }
    }
}
