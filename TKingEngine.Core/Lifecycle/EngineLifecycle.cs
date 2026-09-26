using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Lifecycle
{
    /// <summary>
    ///     ⚙️ <b>Core runtime lifecycle dispatcher</b> managing the execution of registered engine systems across their assigned lifecycle phases.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🩷 Acts as the central dispatch point for lifecycle-driven engine systems.
    ///         Systems are registered into phase-specific execution lists and invoked
    ///         sequentially according to their registration order.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 The lifecycle phases are separated into initialization, pre-tick, tick,
    ///         fixed tick, post-tick, rendering, and disposal.
    ///     </para>
    ///
    ///     <para>
    ///         📜 Each phase maintains its own registration list and dispatches only systems
    ///         implementing the corresponding lifecycle contract.
    ///     </para>
    ///
    ///     <para>
    ///         🧹 Disposal is the exception to the regular dispatch order and is performed
    ///         in reverse registration order.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related lifecycle contracts:</i>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="IPreTickable"/>
    ///         <seealso cref="ITickable"/>
    ///         <seealso cref="IFixedTickable"/>
    ///         <seealso cref="IPostTickable"/>
    ///         <seealso cref="IRenderable"/>
    ///     </para>
    /// </remarks>

    public sealed class EngineLifecycle
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for lifecycle execution diagnostics.</i></summary>
        private readonly        ILogger     logger;
        private IEngineThreadingContext? threading;
        /// <summary>📦 <i>Logging category used for lifecycle messages.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Core;
        /// <summary>🧭 <i>Logging context identifying the engine lifecycle dispatcher.</i></summary>
        private static readonly string      LogContext  = "EngineLifeCycle";

        /// <summary>📜 <i>Registered systems participating in the initialization phase.</i></summary>
        private readonly List<IInitializable> initializables = [];
        private readonly List<IInitializable> renderInitializables = [];
        /// <summary>📜 <i>Registered systems participating in the pre-tick phase.</i></summary>
        private readonly List<IPreTickable>   preTickable    = [];
        /// <summary>📜 <i>Registered systems participating in the tick phase.</i></summary>
        private readonly List<ITickable>      tickable       = [];
        /// <summary>📜 <i>Registered systems participating in the fixed-tick phase.</i></summary>
        private readonly List<IFixedTickable> fixedTickable  = [];
        /// <summary>📜 <i>Registered systems participating in the post-tick phase.</i></summary>
        private readonly List<IPostTickable>  postTickable   = [];
        /// <summary>📜 <i>Registered systems participating in the render phase.</i></summary>
        private readonly List<IRenderable>    render         = [];
        private readonly List<IGameFramePreparable> framePreparers = [];
        /// <summary>📜 <i>Registered systems participating in the disposal phase.</i></summary>
        private readonly List<IDisposable>    disposables    = [];

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 <b>Initializes a new instance</b> of the <see cref="EngineLifecycle"/> class.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logger used for lifecycle execution diagnostics.</i></param>
        public EngineLifecycle(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger      = logger;
        }

        internal void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this.threading is not null)
                throw new InvalidOperationException("Engine lifecycle threading context is already bound.");

            this.threading = threading;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTRIERUNG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 <b>Registers</b> a system for the initialization phase.
        /// </summary>
        /// <remarks>
        ///     Registered systems are dispatched sequentially during <see cref="InitializeAll"/>.
        /// </remarks>
        /// <param name="system">⚙️ <i>Initializable system to register.</i></param>
        public void Register(IInitializable system)
        {
            ArgumentNullException.ThrowIfNull(system);

            initializables.Add(system);
        }

        /// <summary>Registers a system whose initialization allocates Render-owned resources.</summary>
        public void RegisterRenderInitializable(IInitializable system)
        {
            ArgumentNullException.ThrowIfNull(system);
            renderInitializables.Add(system);
        }

        /// <summary>
        ///     📜 <b>Registers</b> a system for the pre-tick phase.
        /// </summary>
        /// <remarks>
        ///     Registered systems are dispatched during <see cref="PreTickUpdate"/>.
        /// </remarks>
        /// <param name="system">⚙️ <i>Pre-tickable system to register.</i></param>
        public void RegisterPreUpdate(IPreTickable system)
            => preTickable.Add(system);

        /// <summary>
        ///     📜 <b>Registers</b> a system for the tick phase.
        /// </summary>
        /// <remarks>
        ///     Registered systems are dispatched during <see cref="TickUpdate"/>.
        /// </remarks>
        /// <param name="system">⚙️ <i>Tickable system to register.</i></param>
        public void RegisterUpdate(ITickable system)
            => tickable.Add(system);
        
        /// <summary>
        ///     📜 <b>Registers</b> a system for the fixed-tick phase.
        /// </summary>
        /// <remarks>
        ///     Registered systems are dispatched during <see cref="FixedTickUpdate"/>.
        /// </remarks>
        /// <param name="system">⚙️ <i>Fixed-tickable system to register.</i></param>
        public void RegisterFixedUpdate(IFixedTickable system)
            => fixedTickable.Add(system);

        /// <summary>
        ///     📜 <b>Registers</b> a system for the post-tick phase.
        /// </summary>
        /// <remarks>
        ///     Registered systems are dispatched during <see cref="PostTickUpdate"/>.
        /// </remarks>
        /// <param name="system">⚙️ <i>Post-tickable system to register.</i></param>
        public void RegisterPostUpdate(IPostTickable system)
            => postTickable.Add(system);

        /// <summary>
        ///     📜 <b>Registers</b> a system for the render phase.
        /// </summary>
        /// <remarks>
        ///     Registered systems are dispatched during <see cref="Render"/>.
        /// </remarks>
        /// <param name="system">⚙️ <i>Renderable system to register.</i></param>
        public void RegisterRender(IRenderable system)
            => render.Add(system);

        /// <summary>Registers Game-owned frame preparation before the immutable render handoff.</summary>
        public void RegisterFramePreparer(IGameFramePreparable system)
        {
            ArgumentNullException.ThrowIfNull(system);
            framePreparers.Add(system);
        }

        /// <summary>
        ///     📜 <b>Registers</b> a system for the disposal phase.
        /// </summary>
        /// <remarks>
        ///     Registered systems are dispatched during <see cref="DisposeAll"/>
        ///     in reverse registration order.
        /// </remarks>
        /// <param name="system">⚙️ <i>Disposable system to register.</i></param>
        public void Register(IDisposable system)
            => disposables.Add(system);

        // ════════════════════════════════════════════════════════════════════════════════
        // EXECUTION
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 <b>Dispatches</b> the initialization phase to all registered <see cref="IInitializable"/> systems.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Invokes <see cref="IInitializable.Initialize"/> sequentially in registration order.
        ///     </para>
        ///
        ///     <para>
        ///         🖨️ Logs the number of registered systems before dispatch and completion after dispatch.
        ///     </para>
        /// </remarks>
        public void InitializeAll()
        {
            threading?.RequireRole(ThreadRole.Platform);

            logger.Debug(
                LogCategory,
                LogContext,
                $"Initializing systems: {initializables.Count}"
            );

            for (int i = 0; i < initializables.Count; i++)
                initializables[i].Initialize();

            logger.Info(
                LogCategory,
                LogContext,
                "All systems initialized."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRE-UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 <b>Dispatches</b> the pre-tick phase to all registered <see cref="IPreTickable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Executes the registered pre-tick systems sequentially using the supplied frame delta time.
        /// </remarks>
        /// <param name="preDeltatime">⌛ <i>Variable frame delta time in seconds.</i></param>
        public void PreTickUpdate(double preDeltatime)
        {
            threading?.RequireRole(ThreadRole.Game);

            for (int i = 0; i < preTickable.Count; i++)
                preTickable[i].PreTick(preDeltatime);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 <b>Dispatches</b> the tick phase to all registered <see cref="ITickable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Executes the registered tick systems sequentially using the supplied delta time.
        /// </remarks>
        /// <param name="deltatime">⌛ <i>Delta time in seconds supplied to the tick phase.</i></param>
        public void TickUpdate(double deltatime)
        {
            threading?.RequireRole(ThreadRole.Game);

            for (int i = 0; i < tickable.Count; i++)
                tickable[i].Tick(deltatime);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FIXED-UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⏱️ <b>Dispatches</b> the fixed-tick phase to all registered <see cref="IFixedTickable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Executes the registered fixed-tick systems sequentially using the supplied fixed delta time.
        /// </remarks>
        /// <param name="fixedDeltatime">⏱️ <i>Fixed delta time step in seconds.</i></param>
        public void FixedTickUpdate(double fixedDeltatime)
        {
            threading?.RequireRole(ThreadRole.Game);

            for (int i = 0; i < fixedTickable.Count; i++)
                fixedTickable[i].FixedTick(fixedDeltatime);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // POST-UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 <b>Dispatches</b> the post-tick phase to all registered <see cref="IPostTickable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Executes the registered post-tick systems sequentially using the supplied frame delta time.
        /// </remarks>
        /// <param name="postDeltatime">⌛ <i>Variable frame delta time in seconds.</i></param>
        public void PostTickUpdate(double postDeltatime)
        {
            threading?.RequireRole(ThreadRole.Game);

            for (int i = 0; i < postTickable.Count; i++)
                postTickable[i].PostTick(postDeltatime);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖥️ <b>Dispatches</b> the render phase to all registered <see cref="IRenderable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Executes each registered renderable system sequentially and supplies
        ///     the current <see cref="FrameContext"/>.
        /// </remarks>
        /// <param name="frameContext">📋 <i>Frame context supplied to the registered renderable systems.</i></param>
        public void Render(FrameContext frameContext)
        {
            threading?.RequireRole(ThreadRole.Render);

            for (int i = 0; i < render.Count; i++)
                render[i].Render(frameContext);
        }

        /// <summary>Initializes Render-owned systems on the physical Render thread.</summary>
        public void InitializeRenderAll()
        {
            threading?.RequireRole(ThreadRole.Render);

            logger.Debug(
                LogCategory,
                LogContext,
                $"Initializing Render systems: {renderInitializables.Count}"
            );

            for (int i = 0; i < renderInitializables.Count; i++)
                renderInitializables[i].Initialize();

            logger.Info(
                LogCategory,
                LogContext,
                "All Render systems initialized."
            );
        }

        /// <summary>Runs Game-owned frame preparation before data crosses to Render.</summary>
        public void PrepareFrame(FrameContext frameContext)
        {
            threading?.RequireRole(ThreadRole.Game);

            ArgumentNullException.ThrowIfNull(frameContext);

            if (threading?.CancellationToken.IsCancellationRequested == true)
                return;

            for (int i = 0; i < framePreparers.Count; i++)
            {
                if (threading?.CancellationToken.IsCancellationRequested == true)
                    return;
                framePreparers[i].PrepareFrame(frameContext);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 <b>Dispatches</b> the disposal phase to all registered <see cref="IDisposable"/> systems in reverse registration order.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Invokes <see cref="IDisposable.Dispose"/> from the last registered system
        ///         toward the first registered system.
        ///     </para>
        ///
        ///     🖨️ Logs the number of registered systems before dispatch and completion after dispatch.
        /// </remarks>
        public void DisposeAll()
        {
            threading?.RequireRole(ThreadRole.Platform);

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
