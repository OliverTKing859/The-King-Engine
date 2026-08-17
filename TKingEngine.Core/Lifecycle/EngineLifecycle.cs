using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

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
    ///         🧱 <i>Related classes:</i>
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
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Core;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "EngineLifeCycle";

        /// <summary>📜 <i>List of registered initializable systems.</i></summary>
        private readonly List<IInitializable> initializables = [];
        /// <summary>📜 <i>List of registered pre-tickable systems.</i></summary>
        private readonly List<IPreTickable>   preTickable    = [];
        /// <summary>📜 <i>List of registered tickable systems.</i></summary>
        private readonly List<ITickable>      tickable       = [];
        /// <summary>📜 <i>List of registered fixed-step-tickable systems.</i></summary>
        private readonly List<IFixedTickable> fixedTickable  = [];
        /// <summary>📜 <i>List of registered post-tickable systems.</i></summary>
        private readonly List<IPostTickable>  postTickable   = [];
        /// <summary>📜 <i>List of registered renderable systems.</i></summary>
        private readonly List<IRenderable>    render         = [];
        /// <summary>📜 <i>List of registered disposable systems.</i></summary>
        private readonly List<IDisposable>    disposables    = [];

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
        public EngineLifecycle(ILogger logger)
        {
            this.logger      = logger;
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

        public void RegisterFixedUpdate(IFixedTickable system)
            => fixedTickable.Add(system);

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
        ///         Invokes <see cref="IInitializable.Initialize"/> in registration order.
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
        ///     Executes every frame prior to the main variable update loop to prepare frame states.
        /// </remarks>
        /// <param name="preDeltatime">⌛ <i>Variable frame delta time in seconds.</i></param>
        public void PreTickUpdate(double preDeltatime)
        {
            for (int i = 0; i < preTickable.Count; i++)
            {
                preTickable[i].PreTick(preDeltatime);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🕰️ <b>Dispatches</b> the variable update tick phase to all registered <see cref="ITickable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Executed in the main update loop in every frame.
        /// </remarks>
        /// <param name="deltatime">⏱️ <i>Fixed delta time step in seconds.</i></param>
        public void TickUpdate(double deltatime)
        {
            for (int i = 0; i < tickable.Count; i++)
            {
                tickable[i].Tick(deltatime);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FIXED-UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// ⏱️ <b>Dispatches</b> the fixed update tick phase to all registered < see cref = "IFixedTickable" /> systems.
        /// </summary>
        /// <remarks>
        ///     Called zero or more times per variable frame depending on the fixed time-step accumulator.
        /// </remarks>
        /// <param name="fixedDeltatime">⏱️ <i>Fixed delta time step in seconds.</i></param>
        public void FixedTickUpdate(double fixedDeltatime)
        {
            for (int i = 0; i < fixedTickable.Count; i++)
            {
                fixedTickable[i].FixedTick(fixedDeltatime);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // POST-UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 <b>Dispatches</b> the post-tick phase to all registered <see cref="IPostTickable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Executes every frame after all variable tick iterations have completed.
        /// </remarks>
        /// <param name="postDeltatime">🕰️ <i>Variable frame delta time in seconds.</i></param>
        public void PostTickUpdate(double postDeltatime)
        {
            for (int i = 0; i < postTickable.Count; i++)
            {
                postTickable[i].PostTick(postDeltatime);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 <b>Dispatches</b> the render phase to all registered <see cref="IRenderable"/> systems.
        /// </summary>
        /// <remarks>
        ///     Invokes each registered renderable system once per render frame and provides
        ///     the immutable <see cref="FrameContext"/> snapshot for visual state evaluation
        ///     and rendering.
        /// </remarks>
        /// <param name="alpha">📋 <i>Immutable frame state containing frame timing, interpolation, and framebuffer information.</i></param>
        public void Render(FrameContext frameContext)
        {
            for (int i = 0; i < render.Count; i++)
            {
                render[i].Render(frameContext);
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
