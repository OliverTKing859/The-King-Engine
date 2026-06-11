using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Event;
using TKingEngine.Abstractions.Engine.Math;
using TKingEngine.Abstractions.Engine.Runtime.Game;

using TKingEngine.Core.Engine.Context;
using TKingEngine.Core.Engine.Lifecycle;
using TKingEngine.Core.Time;

namespace TKingEngine.Core.Engine.Loop
{
    /// <summary>
    ///     Drives the engine's main loop by subscribing to window platform events
    ///     and orchestrating the <see cref="EngineLifecycle"/> tick phases and
    ///     <see cref="IGame"/> update calls each frame.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The loop connects four platform events to internal handlers:
    ///         <list type="bullet">
    ///             <item><term>Loaded</term><description>Centres the window and initialises all registered systems.</description></item>
    ///             <item><term>Updated</term><description>Advances time, runs pre/post ticks, and drives fixed-step simulation.</description></item>
    ///             <item><term>Rendered</term><description>Issues the render tick with the interpolation alpha for sub-step smoothing.</description></item>
    ///             <item><term>OnClose</term><description>Disposes all registered systems in reverse registration order.</description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Core</c>.
    ///         Depends on <see cref="EngineContext"/>, <see cref="EngineLifecycle"/>,
    ///         and the <see cref="IGame"/> abstraction from <c>TKingEngine.Abstractions</c>.
    ///     </para>
    ///     
    ///     ⚠️ Main-thread only.
    ///     Coordinates the engine execution pipeline and lifecycle dispatch.
    /// </remarks>
    public sealed class EngineLoop
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly ILogger            logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Core;
        // ═══ Logging Context
        private static readonly string      LogContext  = "EngineLoop";

        // ═══ Engine Context
        private readonly EngineContext context;

        // ═══ IGame Engine
        private readonly IGame game;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the engine lifecycle registry.
        /// </summary>
        public EngineLifecycle Lifecycle { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the engine loop and creates its <see cref="EngineLifecycle"/>.
        /// </summary>
        /// <param name="context">The shared runtime context providing time, window, and services.</param>
        /// <param name="game">The game implementation driven by the loop's update ticks.</param>
        /// <param name="logger">Logger for lifecycle diagnostics.</param>
        public EngineLoop(
            TimeManager   timeManager,
            EngineContext context,
            IGame         game,
            ILogger       logger
            )
        {
            this.context     = context;
            this.game        = game;
            this.logger      = logger;

            Lifecycle = new EngineLifecycle(
                logger,
                timeManager
            );
        }

        // ════════════════════════════════════════════════════════════
        // RUN
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers all window callbacks and starts the platform event loop.
        ///     Blocks until the window is closed.
        /// </summary>
        public void Run()
        {
            context.Window.Loaded   += OnLoad;
            context.Window.Updated  += OnUpdate;
            context.Window.Rendered += OnRender;
            context.Window.OnResize += OnResize;
            context.Window.OnClose  += OnClose;

            logger.Info(
                LogCategory,
                LogContext,
                "Starting engine runtime loop."
            );

            // ═══ Enter platform message loop
            context.Window.Run();
        }

        // ════════════════════════════════════════════════════════════
        // ONLOAD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Invoked once when the native window and GL context are ready.
        ///     Centres the window and initialises all registered systems.
        /// </summary>
        private void OnLoad()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Initializing engine runtime."
            );

            // ═══ Center the window before initialization
            context.Window.Center();

            // ═══ Initialize all registered lifecycle systems
            Lifecycle.InitializeAll();

            logger.Info(
                LogCategory,
                LogContext,
                "Engine runtime initialized."
            );
        }

        // ════════════════════════════════════════════════════════════
        // ONUPDATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Invoked once per platform frame with the raw delta time in seconds.
        ///     Runs pre-tick, variable game update, fixed simulation ticks, and post-tick.
        /// </summary>
        /// <param name="delta">Elapsed time in seconds since the previous frame.</param>
        /// <remarks>
        ///     Fixed ticks are consumed from the accumulator maintained by
        ///     <see cref="EngineContext.FixedTime"/>. Zero or more fixed ticks may
        ///     execute per variable frame depending on the accumulator state.
        /// </remarks>
        private void OnUpdate(double delta)
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "OnUpdate"
            );

            context.Time.BeginFrame(
                delta
            );

            var dt = (float)context.Time.DeltaTime;

            Lifecycle.TickPre(
                dt
            );

            int ticks = context.FixedTime.ConsumeFixedTicks();

            for (int i = 0; i < ticks; i++)
            {
                // BUGGY
                //game.FixedUpdate((float)context.FixedTime.FixedDeltaTime);
                Lifecycle.TickUpdate(context.FixedTime.FixedDeltaTime);
            }

            game.Update(
                dt
            );

            Lifecycle.TickPost(
                dt
            );
        }

        // ════════════════════════════════════════════════════════════
        // ONRENDER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Invoked once per platform render frame.
        ///     Passes the interpolation alpha to all registered renderable systems
        ///     for sub-step smoothing.
        /// </summary>
        /// <param name="delta">Elapsed time in seconds since the previous render frame.</param>
        private void OnRender(
            double delta
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "OnRender"
            );

            double alpha = context.FixedTime.GetInterpolationAlpha();

            Lifecycle.Render(
                alpha
            );
        }

        // ════════════════════════════════════════════════════════════
        // ONRESIZE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Publishes a GPU-agnostic <see cref="WindowResizedEvent"/> on the engine event bus.
        /// GPU-backend subscribers (e.g. VulkanSwapchainManager) react independently —
        /// the window layer never references any graphics API.
        /// </summary>
        private void OnResize(
            Vec2D<int> size
            )
        {
            context.Events.Publish(new WindowResizedEvent
            {
                Width  = (uint)Math.Max(
                    0,
                    size.X
                ),

                Height = (uint)Math.Max(
                    0,
                    size.Y
                )
            });

            logger.Debug(
                LogCategory,
                LogContext,
                $"Window resized: {size.X}×{size.Y} — publishing WindowResizedEvent."
            );
        }

        // ════════════════════════════════════════════════════════════
        // ONCLOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Invoked when the window close signal is received.
        ///     Disposes all registered lifecycle systems in reverse registration order.
        /// </summary>
        private void OnClose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Engine shutdown initiated."
            );

            // ═══ Dispose lifecycle systems in reverse registration order
            Lifecycle.DisposeAll();

            logger.Info(
                LogCategory,
                LogContext,
                "Engine shutdown completed."
            );
        }
    }
}
