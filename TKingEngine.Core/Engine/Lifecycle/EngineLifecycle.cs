using TKingEngine.Abstractions.Engine.Core.Lifecycle;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Core.Time;

namespace TKingEngine.Core.Engine.Lifecycle
{
    /// <summary>
    ///     Core runtime lifecycle dispatcher that manages all engine execution phases
    ///     including initialization, fixed update, variable update, rendering, and disposal.
    /// </summary>
    /// <remarks>
    ///     The lifecycle acts as a central execution hub for all engine systems.
    ///     Systems register themselves into phase-specific lists and are executed
    ///     in deterministic order during the engine loop.
    ///     
    ///     ⚠️ Main-thread only.
    ///     Coordinates the engine execution pipeline and lifecycle dispatch.
    /// </remarks>
    public sealed class EngineLifecycle
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly ILogger            logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Core;
        // ═══ Logging Context
        private static readonly string      LogContext  = "EngineLifeCycle";

        // ═══ Registered systems per execution phase
        private readonly List<IInitializable> initializables = [];
        private readonly List<IPreTickable>   preTickable    = [];
        private readonly List<ITickable>      tickable       = [];
        private readonly List<IPostTickable>  postTickable   = [];
        private readonly List<IRenderable>    render         = [];
        private readonly List<IDisposable>    disposables    = [];

        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     The time manager handling frame timing and fixed-timestep scaling.
        /// </summary>
        public TimeManager timeManager;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the lifecycle manager.
        /// </summary>
        /// <param name="logger">Logger for init and dispose diagnostics.</param>
        public EngineLifecycle(
            ILogger logger,
            TimeManager timeManager
            )
        {
            this.logger      = logger;
            this.timeManager = timeManager;
        }

        // ════════════════════════════════════════════════════════════
        // REGISTRIERUNG
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers a system for initialization phase execution.
        /// </summary>
        /// <param name="system">System that will receive Initialize call.</param>
        public void Register(IInitializable system)
            => initializables.Add(system);

        /// <summary>
        /// Registers <paramref name="system"/> to receive a pre-tick call each frame (e.g. input polling).
        /// </summary>
        /// <param name="system">The system to pre-tick.</param>
        public void RegisterPreUpdate(IPreTickable system)
            => preTickable.Add(system);

        /// <summary>
        /// Registers <paramref name="system"/> to receive a fixed-step tick (e.g. physics).
        /// </summary>
        /// <param name="system">The system to tick.</param>
        public void RegisterUpdate(ITickable system)
            => tickable.Add(system);

        /// <summary>
        /// Registers <paramref name="system"/> to receive a post-tick call each frame (e.g. dirty-flag flush).
        /// </summary>
        /// <param name="system">The system to post-tick.</param>
        public void RegisterPostUpdate(IPostTickable system)
            => postTickable.Add(system);

        /// <summary>
        /// Registers <paramref name="system"/> to receive a render call each frame.
        /// </summary>
        /// <param name="system">The system to render.</param>
        public void RegisterRender(IRenderable system)
            => render.Add(system);

        /// <summary>
        /// Registers a system for disposal phase execution.
        /// </summary>
        /// <param name="system">System that will be disposed on engine shutdown.</param>
        public void Register(IDisposable system)
            => disposables.Add(system);

        // ════════════════════════════════════════════════════════════
        // EXECUTION
        // ════════════════════════════════════════════════════════════
        // ═══ Initialization
        /// <summary>
        ///     Calls <c>Initialize</c> on every registered <see cref="IInitializable"/>
        ///     in registration order.
        /// </summary>
        /// <remarks>Should be called exactly once, during the window-loaded callback.</remarks>
        public void InitializeAll()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Initializing systems: {initializables.Count}"
            );

            for (int i = 0; i < initializables.Count; i++)
                initializables[i].Initialize();

            timeManager.Reset();

            logger.Info(
                LogCategory,
                LogContext,
                "All systems initialized."
            );
        }

        // ════════════════════════════════════════════════════════════
        // ═══ PreUpdate   → Input, Time
        /// <summary>
        ///     Dispatches the pre-tick phase to all registered <see cref="IPreTickable"/> systems.
        /// </summary>
        /// <param name="delta">Variable frame delta time in seconds.</param>
        public void TickPre(double delta)
        {
            for (int i = 0; i < preTickable.Count; i++)
                preTickable[i].TickPre(delta);
        }

        // ════════════════════════════════════════════════════════════
        // ═══ Update      → Gameplay, Physics (fixed-step)
        /// <summary>
        ///     Dispatches the fixed update tick to all registered <see cref="ITickable"/> systems.
        ///     Called zero or more times per variable frame depending on the fixed accumulator.
        /// </summary>
        /// <param name="delta">Fixed delta time in seconds.</param>
        public void TickUpdate(double delta)
        {
            for (int i = 0; i < tickable.Count; i++)
                tickable[i].Tick(delta);
        }

        // ════════════════════════════════════════════════════════════
        // ═══ PostUpdate  → Cleanup, Mesh rebuild
        /// <summary>
        ///     Dispatches the post-tick phase to all registered <see cref="IPostTickable"/> systems.
        /// </summary>
        /// <param name="delta">Variable frame delta time in seconds.</param>
        public void TickPost(double delta)
        {
            for (int i = 0; i < postTickable.Count; i++)
                postTickable[i].TickPost(delta);
        }

        // ════════════════════════════════════════════════════════════
        // ═══ Render      → Draw calls, UI overlay
        /// <summary>
        ///     Dispatches the render phase to all registered <see cref="IRenderable"/> systems.
        /// </summary>
        /// <param name="alpha">
        ///     Interpolation alpha in [0, 1] for sub-step smoothing.
        ///     Derived from the fixed-step accumulator remainder.
        /// </param>
        public void Render(double alpha)
        {
            for (int i = 0; i < render.Count; i++)
                render[i].Render(alpha);
        }

        // ════════════════════════════════════════════════════════════
        // ═══ Dispose
        /// <summary>
        ///     Calls <c>Dispose</c> on every registered <see cref="IDisposable"/>
        ///     in reverse registration order (stack-unwind semantics).
        /// </summary>
        /// <remarks>Should be called exactly once, during the window-close callback.</remarks>
        public void DisposeAll()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Disposing systems: {disposables.Count}"
            );

            for (int i = disposables.Count - 1; i >= 0; i--)
                disposables[i].Dispose();

            
            logger.Info(
                LogCategory,
                LogContext,
                "All systems disposed."
            );
        }
    }
}
