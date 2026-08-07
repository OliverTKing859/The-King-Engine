using System.Timers;
using TKingEngine.Abstractions.Core.Frame;
using TKingEngine.Abstractions.Core.Time;
using TKingEngine.Abstractions.Game;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.API;
using TKingEngine.Abstractions.Module.Window.Event;

using TKingEngine.Core.Context;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Core.Loop
{
    /// <summary>
    ///     🔄 <b>Main execution loop</b> driving frame processing and lifecycle dispatch.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Connects platform window events directly to internal lifecycle tick phases and game updates:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="OnLoad"/></term>
    ///                 <description>🟢 <i>Centers window host and initializes registered systems.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnUpdate"/></term>
    ///                 <description>⏱️ <i>Advances frame timing through <see cref="ITimeUpdater"/>, executes variable updates, and consumes fixed ticks.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnRender"/></term>
    ///                 <description>🔄 <i>Dispatches render ticks using sub-step interpolation alpha.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnResize"/></term>
    ///                 <description>🎆 <i>Publishes window resize signals across the internal event bus.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnClose"/></term>
    ///                 <description>🧹 <i>Triggers system disposal in reverse registration order.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="EngineLifecycle"/>
    ///         <seealso cref="EngineContext"/>
    ///         <seealso cref="ITimeUpdater"/>
    ///         <seealso cref="IGameApplication"/>
    ///         <seealso cref="IWindowHost"/>
    ///     </para>
    /// </remarks>
    public sealed class EngineLoop
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Core;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "EngineLoop";
        
        /// <summary>⏱️ <i>Updates frame timing and advances engine time state.</i></summary>
        private readonly ITimeUpdater timeUpdater;
        /// <summary>🪟 <i>Platform window host abstraction.</i></summary>
        private readonly IWindowHost  window;
        /// <summary>🎮 <i>Core game entry point instance.</i></summary>
        private readonly IGameApplication        game;
        
        /// <summary>📒 <i>Shared runtime context container.</i></summary>
        private readonly EngineContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🩷 Central lifecycle manager driving system tick execution.</summary>
        public EngineLifecycle Lifecycle { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineLoop"/> class.
        /// </summary>
        /// <remarks>
        ///     Wires core dependencies and creates the internal <see cref="EngineLifecycle"/> manager.
        /// </remarks>
        /// <param name="context">📒 <i>Shared runtime context providing time, services, and event dispatchers.</i></param>
        /// <param name="timeUpdater">⏱️ <i>Frame timing updater responsible for advancing runtime clocks.</i></param>
        /// <param name="window">🪟 <i>Native window host providing platform message events.</i></param>
        /// <param name="game">⚙️ <i>Target game instance receiving frame and fixed updates.</i></param>
        /// <param name="logger">🖨️ <i>Logger service for runtime diagnostic output.</i></param>
        public EngineLoop(
            EngineContext    context,
            ITimeUpdater     timeUpdater,
            IWindowHost      window,
            IGameApplication game,
            ILogger          logger
            )
        {
            this.timeUpdater = timeUpdater;
            this.context     = context;
            this.window      = window;

            this.game        = game;
            this.logger      = logger;

            Lifecycle = new EngineLifecycle(logger);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUN
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Binds window callbacks and enters the primary platform event loop.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Blocks execution on the main thread until the platform window receives a close signal.
        ///     </para>
        ///     <para>
        ///         ⛔ Main-Thread <b>ONLY</b>.
        ///     </para>
        /// </remarks>
        public void Run()
        {
            window.Loaded   += OnLoad;
            window.Updated  += OnUpdate;
            window.Rendered += OnRender;
            window.OnResize += OnResize;
            window.OnClose  += OnClose;

            logger.Info(
                LogCategory,
                LogContext,
                "Starting engine loop."
            );

            // ═══ Enter platform message loop
            window.Run();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ONLOAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Handles window load phase by centering host and initializing lifecycle systems.
        /// </summary>
        /// <remarks>
        ///     Invoked once when the native window and graphics context are ready.
        ///     Resets runtime timing state and initializes all registered lifecycle systems before entering the frame loop.
        /// </remarks>
        private void OnLoad()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Initializing TKingEngine loop."
            );

            // ═══ Center the window before initialization
            window.Center();

            timeUpdater.Reset();

            // ═══ Initialize all registered lifecycle systems
            Lifecycle.InitializeAll();

            logger.Info(
                LogCategory,
                LogContext,
                "TKingEngine is fully Complete."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ONUPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⏱️ Processes frame updates, pre/fixed/post ticks, and consumes fixed simulation steps.
        /// </summary>
        /// <remarks>
        ///     Processes the current frame by advancing runtime time through <see cref = "ITimeUpdater" />,
        ///     dispatching lifecycle phases, and consuming deterministic fixed simulation steps.
        /// </remarks>
        /// <param name="deltatime">⌛ <i>Elapsed delta time in seconds since the previous frame.</i></param>
        private void OnUpdate(double deltatime)
        {
            logger.Trace(
                LogCategory,
                LogContext,
                "OnUpdate"
            );

            timeUpdater.BeginFrame(deltatime);

            double tick = context.Time.DeltaTime;

            Lifecycle.PreTickUpdate(tick);

            Lifecycle.TickUpdate(tick);

            int fixedTicks = context.FixedTime.ConsumeFixedTicks();

            for (int i = 0; i < fixedTicks; i++)
            {
                Lifecycle.FixedTickUpdate(context.FixedTime.FixedDeltaTime);
            }

            Lifecycle.PostTickUpdate(tick);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ONRENDER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// 🔄 Builds the current <see cref="FrameContext"/> and dispatches the render phase.
        /// </summary>
        /// <remarks>
        ///     Creates an immutable frame snapshot from the current <see cref="EngineContext"/>
        ///     timing state, including frame identification, variable delta time,
        ///     fixed-step interpolation, and framebuffer dimensions.
        /// </remarks>
        /// <param name="delta">⌛ <i>Elapsed time reported by the window render callback since the previous render frame.</i></param>
        private void OnRender(double delta)
        {
            logger.Trace(
                LogCategory,
                LogContext,
                "OnRender"
            );

            FrameContext frameContext = new()
            {
                FrameId   = context.FrameTime.FrameID,
                DeltaTime = (double)context.Time.DeltaTime,
                Alpha     = (double)context.FixedTime.GetInterpolationAlpha(),
                Width     = 0,
                Height    = 0
            };

            Lifecycle.Render(frameContext);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ONRESIZE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎆 Publishes window resize notifications onto the global event bus.
        /// </summary>
        /// <remarks>
        ///     Publishes a <see cref="WindowResizedEvent"/> to decouple windowing events from GPU-specific backends.
        /// </remarks>
        /// <param name="size">New window dimensions in pixels.</param>
        private void OnResize(Vec2I<int> size)
        {
            context.Events.Publish(
                new WindowResizedEvent
                {
                    Width  = (uint)Math.Max(
                        0,
                        size.X
                    ),

                    Height = (uint)Math.Max(
                        0,
                        size.Y
                    )
                }
            );

            logger.Debug(
                LogCategory,
                LogContext,
                $"Window resized: {size.X}×{size.Y} — publishing WindowResizedEvent."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ONCLOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Handles shutdown sequence by disposing registered systems in reverse order.
        /// </summary>
        /// <remarks>
        ///     Invoked when a close signal is issued by the platform window to release all managed and unmanaged engine resources.
        /// </remarks>
        private void OnClose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "TKingEngine shutdown initiated."
            );

            // ═══ Dispose lifecycle systems in reverse registration order
            Lifecycle.DisposeAll();

            logger.Info(
                LogCategory,
                LogContext,
                "TKingEngine shutdown completed."
            );
        }
    }
}
