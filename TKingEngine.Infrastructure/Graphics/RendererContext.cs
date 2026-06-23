using System;
using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics
{
    /// <summary>
    ///     Captures all construction-time context required to build a renderer backend.
    ///     Created once during the Activate phase and forwarded to
    ///     <see cref="RendererBackendResolver.Resolve"/>.
    /// </summary>
    /// <remarks>
    ///     Window handle and event bus are wrapped in deferred providers because
    ///     they are guaranteed valid only after the window has been fully loaded.
    ///
    ///     Layer: TKingEngine.Infrastructure (seam between Root and Infrastructure)
    /// </remarks>
    public sealed class RendererContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>Deferred provider — resolved at Activate time, after window is loaded.</summary>
        public Func<INativeWindowHandle> WindowHandleProvider { get; }

        /// <summary>Deferred provider — resolved at Activate time.</summary>
        public Func<IEventBus> EventBusProvider { get; }

        /// <summary>Shared engine logger.</summary>
        public ILogger Logger { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public RendererContext(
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
