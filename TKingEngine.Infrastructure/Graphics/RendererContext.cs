using System;

using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Modules.Registry;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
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
    ///         Window handle and event bus are stored as <see cref="Func{T}"/> delegates
    ///         because they are only safe to evaluate during the Activate phase,
    ///         after the window has been created and all modules have been wired.
    ///     </para>
    ///     <para>
    ///         The module-system properties (<see cref="ModuleContext"/>,
    ///         <see cref="ModuleRegistry"/>, <see cref="RuntimeRegistry"/>) are
    ///         direct references — they are owned by the Engine Composition Root
    ///         and are fully materialized before the Activate phase begins.
    ///     </para>
    ///
    ///     Layer: TKingEngine.Infrastructure.Graphics → TKingEngine.Abstractions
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
        ///     Engine-global module resolution context.
        ///     Owned by the Engine Composition Root and shared across all orchestrators.
        /// </summary>
        public IModuleContext ModuleContext { get; }

        /// <summary>
        ///     Engine-global module registry.
        ///     Owned by the Engine Composition Root and shared across all orchestrators.
        /// </summary>
        public IModuleRegistry ModuleRegistry { get; }

        /// <summary>
        ///     Engine-global runtime callback registry.
        ///     Owned by the Engine Composition Root and shared across all orchestrators.
        /// </summary>
        public IRuntimeRegistry RuntimeRegistry { get; }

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
        ///     Initializes the renderer context with all required dependencies.
        /// </summary>
        /// <param name="windowHandleProvider">
        ///     Returns the native window handle when invoked.
        ///     Must not be called before the window is loaded.
        /// </param>
        /// <param name="eventBusProvider">
        ///     Returns the engine event bus when invoked.
        /// </param>
        /// <param name="moduleContext">
        ///     Engine-global module context from the Engine Composition Root.
        /// </param>
        /// <param name="moduleRegistry">
        ///     Engine-global module registry from the Engine Composition Root.
        /// </param>
        /// <param name="runtimeRegistry">
        ///     Engine-global runtime registry from the Engine Composition Root.
        /// </param>
        /// <param name="logger">Shared engine logger.</param>
        /// <param name="config">
        ///     Renderer configuration. Defaults to <see cref="RendererConfig"/> defaults
        ///     when <see langword="null"/>.
        /// </param>
        public RendererContext(
            Func<INativeWindowHandle> windowHandleProvider,
            Func<IEventBus>           eventBusProvider,
            IModuleContext            moduleContext,
            IModuleRegistry           moduleRegistry,
            IRuntimeRegistry          runtimeRegistry,
            ILogger                   logger,
            RendererConfig?           config = null
            )
        {
            WindowHandleProvider = windowHandleProvider;
            EventBusProvider     = eventBusProvider;

            ModuleContext        = moduleContext;
            ModuleRegistry       = moduleRegistry;
            RuntimeRegistry      = runtimeRegistry;

            Logger               = logger;
            Config               = config ?? new RendererConfig();
        }
    }
}
