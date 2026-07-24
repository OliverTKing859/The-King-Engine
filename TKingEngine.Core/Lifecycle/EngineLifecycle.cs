using TKingEngine.Abstractions.Core.Lifecycle;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Core.Time;

namespace TKingEngine.Core.Lifecycle
{
    /// <summary>
    ///     ⚙️ Core runtime <b>lifecycle dispatcher</b> that manages all engine <b>execution phases</b>
    ///     including initialization, pre-tick, fixed tick, post-tick, rendering, and disposal.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🩷 The <b>lifecycle dispatcher</b> acts as a central execution hub for all engine systems.
    ///         Systems register themselves into phase-specific execution lists and are dispatched
    ///         in <b>deterministic order</b> during the engine loop.
    ///     </para>
    ///
    ///     <para>
    ///         The <b>execution pipeline</b> consists of six distinct lifecycle phases:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><i>Initialization</i></term>
    ///                 <description>🟢 <i>One-time setup and initialization of registered systems.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><i>Pre-Tick</i></term>
    ///                 <description>🔄 <i>Per-frame early update logic such as input polling.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><i>Tick</i></term>
    ///                 <description>⏱️ <i>Fixed time-step physics and deterministic core updates.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><i>Post-Tick</i></term>
    ///                 <description>🔄 <i>Per-frame late update logic such as camera adjustments or flag flushing.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><i>Render</i></term>
    ///                 <description>🔄 <i>Visual frame rendering and state interpolation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><i>Dispose</i></term>
    ///                 <description>🧹 <i>One-time cleanup and resource disposal during teardown.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         ⛔ Main-Thread <b>ONLY</b>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <see cref="TimeManager"/>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="IPreTickable"/>
    ///         <seealso cref="ITickable"/>
    ///         <seealso cref="IPostTickable"/>
    ///         <seealso cref="IRenderable"/>
    ///     </para>
    /// </remarks>

    public sealed class EngineLifecycle
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly ILogger            logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Core;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "EngineLifeCycle";

        /// <summary>📜 <i>List of registered initializable systems.</i></summary>
        private readonly List<IInitializable> initializables = [];
        /// <summary>📜 <i>List of registered pre-tickable systems.</i></summary>
        private readonly List<IPreTickable>   preTickable    = [];
        /// <summary>📜 <i>List of registered fixed-step tickable systems.</i></summary>
        private readonly List<ITickable>      tickable       = [];
        /// <summary>📜 <i>List of registered post-tickable systems.</i></summary>
        private readonly List<IPostTickable>  postTickable   = [];
        /// <summary>📜 <i>List of registered renderable systems.</i></summary>
        private readonly List<IRenderable>    render         = [];
        /// <summary>📜 <i>List of registered disposable systems.</i></summary>
        private readonly List<IDisposable>    disposables    = [];

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌛ Time manager responsible for handling frame timing and fixed-timestep scaling.</summary>
        public TimeManager timeManager;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineLifecycle"/> class
        ///     with required logging and timing services.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Stores the injected dependencies required to log <b>lifecycle diagnostic events</b>
        ///         and synchronize <b>engine execution timing</b>.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🖨️ <i>Logger instance for lifecycle execution diagnostics.</i></param>
        /// <param name="timeManager">⌛ <i>Time manager controlling frame timing and scaling.</i></param>
        public EngineLifecycle(
            ILogger     logger,
            TimeManager timeManager
            )
        {
            this.logger      = logger;
            this.timeManager = timeManager;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTRIERUNG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a system into the <b>initialization phase queue</b>.
        /// </summary>
        /// <remarks>
        ///     Registered systems are executed sequentially during <see cref="InitializeAll"/>.
        /// </remarks>
        /// <param name="system">⚙️ <i>The initializable system to register.</i></param>
        public void Register(IInitializable system)
            => initializables.Add(system);

        /// <summary>
        ///     📜 Registers a system into the <b>early pre-tick phase queue</b>.
        /// </summary>
        /// <remarks>
        ///     Pre-tick systems are executed every frame prior to main fixed updates.
        /// </remarks>
        /// <param name="system">⚙️ <i>The pre-tickable system to register.</i></param>
        public void RegisterPreUpdate(IPreTickable system)
            => preTickable.Add(system);

        /// <summary>
        ///     📜 Registers a system into the <b>fixed-step tick phase queue</b>.
        /// </summary>
        /// <remarks>
        ///     Fixed-step systems handle deterministic updates such as physics calculations.
        /// </remarks>
        /// <param name="system">⚙️ <i>The tickable system to register.</i></param>
        public void RegisterUpdate(ITickable system)
            => tickable.Add(system);

        /// <summary>
        ///     📜 Registers a system into the <b>late post-tick phase queue</b>.
        /// </summary>
        /// <remarks>
        ///     Post-tick systems run after fixed updates for cleanup or state synchronization.
        /// </remarks>
        /// <param name="system">⚙️ <i>The post-tickable system to register.</i></param>
        public void RegisterPostUpdate(IPostTickable system)
            => postTickable.Add(system);

        /// <summary>
        ///     📜 Registers a system into the <b>render phase queue</b>.
        /// </summary>
        /// <remarks>
        ///     Renderable systems receive a render dispatch with frame interpolation.
        /// </remarks>
        /// <param name="system">⚙️ <i>The renderable system to register.</i></param>
        public void RegisterRender(IRenderable system)
            => render.Add(system);

        /// <summary>
        ///     📜 Registers a system into the <b>shutdown disposal phase queue</b>.
        /// </summary>
        /// <remarks>
        ///     Disposable systems are invoked in reverse registration order during teardown.
        /// </remarks>
        /// <param name="system">⚙️ <i>The disposable system to register.</i></param>
        public void Register(IDisposable system)
            => disposables.Add(system);

        // ════════════════════════════════════════════════════════════════════════════════
        // EXECUTION
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 <b>Executes</b> the initialization phase for all registered <see cref="IInitializable"/> systems.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Invokes <see cref="IInitializable.Initialize"/> in registration order and resets the engine <see cref="TimeManager"/>.
        ///     </para>
        ///     <para>
        ///         Executed synchronously on the main thread during window startup.
        ///     </para>
        /// </remarks>
        public void InitializeAll()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Initializing systems: {initializables.Count}"
            );

            for (int i = 0; i < initializables.Count; i++)
            {
                initializables[i].Initialize();
            }

            timeManager.Reset();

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
        ///     Executes every frame prior to the main fixed update loop to prepare frame states.
        /// </remarks>
        /// <param name="delta">⌛ <i>Variable frame delta time in seconds.</i></param>
        public void TickPre(double delta)
        {
            for (int i = 0; i < preTickable.Count; i++)
            {
                preTickable[i].TickPre(delta);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⏱️ <b>Dispatches</b> the fixed update tick phase to all registered <see cref="ITickable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Called zero or more times per variable frame depending on the fixed time-step accumulator.
        /// </remarks>
        /// <param name="delta">⏱️ <i>Fixed delta time step in seconds.</i></param>
        public void TickUpdate(double delta)
        {
            for (int i = 0; i < tickable.Count; i++)
            {
                tickable[i].Tick(delta);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // POST-UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 <b>Dispatches</b> the post-tick phase to all registered <see cref="IPostTickable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Executes every frame after all fixed tick iterations have completed.
        /// </remarks>
        /// <param name="delta">🕰️ <i>Variable frame delta time in seconds.</i></param>
        public void TickPost(double delta)
        {
            for (int i = 0; i < postTickable.Count; i++)
            {
                postTickable[i].TickPost(delta);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 <b>Dispatches</b> the render phase to all registered <see cref="IRenderable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Invoked once per variable frame with sub-step alpha for visual state smoothing.
        /// </remarks>
        /// <param name="alpha">⌛ <i>Interpolation factor bounded in [0, 1] derived from the fixed-step remainder.</i></param>
        public void Render(double alpha)
        {
            for (int i = 0; i < render.Count; i++)
            {
                render[i].Render(alpha);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 <b>Executes</b> the disposal phase for all registered <see cref="IDisposable"/> systems in reverse order.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Invokes <see cref="IDisposable.Dispose"/> in <b>reverse registration order</b> (stack-unwind order)
        ///         to ensure proper dependency teardown during shutdown.
        ///     </para>
        ///     <para>
        ///         Executed synchronously on the main thread during engine shutdown.
        ///     </para>
        /// </remarks>
        public void DisposeAll()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Disposing systems: {disposables.Count}"
            );

            for (int i = disposables.Count - 1; i >= 0; i--)
            {
                disposables[i].Dispose();
            }

            
            logger.Info(
                LogCategory,
                LogContext,
                "All systems disposed."
            );
        }
    }
}
