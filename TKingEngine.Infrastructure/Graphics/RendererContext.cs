using System;

using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics
{
    /// <summary>
    ///     Carries all context the backend resolver needs to construct
    ///     a fully wired <see cref="IRendererBackend"/>.
    /// </summary>
    /// <remarks>
    ///     <para> 
    ///         All providers are stored as <see cref="Func{T}"/> delegates because
    ///         <see cref="RendererContext"/> is built during the module-registration
    ///         phase — before the window is created and before modules are wired.
    ///         The delegates are evaluated lazily when
    ///         <see cref="IRendererBackendResolver.Resolve"/> is called during
    ///         the Activate phase, at which point all resources are available.
    ///     </para>
    ///     <para>
    ///         ROOT creates this type by name (it lives in Modules.Graphic).
    ///         ROOT never references any Infrastructure type through it.
    ///     </para>
    ///
    ///     Layer: TKingEngine.Modules.Graphic → TKingEngine.Abstractions
    /// </remarks>
    public sealed class RendererContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Deferred provider for the platform-specific native window handle.
        ///     Evaluated after the window has been fully created.
        /// </summary>
        public Func<INativeWindowHandle> WindowHandleProvider { get; }

        /// <summary>
        ///     Deferred provider for the engine event bus.
        ///     Required by backends that subscribe to resize events.
        /// </summary>
        public Func<IEventBus> EventBusProvider { get; }

        /// <summary>
        ///     Shared engine logger passed through to all backend subsystems.
        /// </summary>
        public ILogger Logger { get; }

        /// <summary>
        ///     Backend-independent renderer configuration.
        /// </summary>
        public RendererConfig Config { get; }


        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the renderer context with all deferred providers.
        /// </summary>
        /// <param name="windowHandleProvider">
        ///     Returns the native window handle when invoked.
        ///     Must not be called before the window is loaded.
        /// </param>
        /// <param name="eventBusProvider">
        ///     Returns the engine event bus when invoked.
        /// </param>
        /// <param name="logger">Shared engine logger.</param>
        /// <param name="config">
        ///     Renderer configuration. Defaults to <see cref="RendererConfig"/> defaults
        ///     when <see langword="null"/>.
        /// </param>
        public RendererContext(
            Func<INativeWindowHandle> windowHandleProvider,
            Func<IEventBus>           eventBusProvider,
            ILogger                   logger,
            RendererConfig?           config = null
            )
        {
            WindowHandleProvider = windowHandleProvider;
            EventBusProvider     = eventBusProvider;
            Logger               = logger;
            Config               = config ?? new RendererConfig();
        }
    }
}
