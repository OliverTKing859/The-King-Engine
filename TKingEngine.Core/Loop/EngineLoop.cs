using System.Diagnostics;
using System.Runtime.ExceptionServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Core.Game;
using TKingEngine.Core.Context;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Time.Timing;
using TKingEngine.Core.Threading;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;
using TKingEngine.Internal.Window.Event;

using TKingEngine.Mathematics.Albredo.Vector2;
using TKingEngine.API.Module.Window;

namespace TKingEngine.Core.Loop
{
    /// <summary>
    ///     🔄 <b>Main engine execution loop</b> connecting platform window callbacks with runtime timing and lifecycle dispatch.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Coordinates the engine's frame execution by receiving platform window events,
    ///         advancing runtime timing, and dispatching the corresponding lifecycle phases.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 The execution flow is driven by the following window callbacks:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="OnLoad"/></term>
    ///                 <description>🟢 <i>Centers the window, resets timing, and initializes registered lifecycle systems.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnUpdate"/></term>
    ///                 <description>⏱️ <i>Advances frame timing and dispatches pre-tick, tick, fixed-tick, and post-tick phases.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnRender"/></term>
    ///                 <description>🖥️ <i>Builds the current <see cref="FrameContext"/> and dispatches the render phase.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnResize"/></term>
    ///                 <description>🎆 <i>Publishes a <see cref="WindowResizedEvent"/> containing the new window dimensions.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnClose"/></term>
    ///                 <description>🧹 <i>Dispatches lifecycle disposal during engine shutdown.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🩷 Owns the <see cref="EngineLifecycle"/> instance responsible for dispatching
    ///         registered engine systems across their individual lifecycle phases.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref="EngineContext"/>
    ///         <seealso cref="EngineLifecycle"/>
    ///         <seealso cref="ITimeUpdater"/>
    ///         <seealso cref="IGame"/>
    ///         <seealso cref="IWindow"/>
    ///         <seealso cref="FrameContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class EngineLoop
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for engine loop diagnostic messages.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category used for engine loop messages.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Core;
        /// <summary>🧭 <i>Logging context identifying the engine loop.</i></summary>
        private static readonly string      LogContext  = nameof(EngineLoop);

        /// <summary>⏱️ <i>Timing updater responsible for advancing the runtime time state.</i></summary>
        private readonly ITimeUpdater timeUpdater;
        /// <summary>🪟 <i>Platform window abstraction providing engine loop callbacks.</i></summary>
        private readonly IEngineLoopWindow? window;
        private readonly WindowId windowId;
        private readonly EngineThreadingContext threading;
        private readonly GameThreadRuntime gameThread;
        private readonly RenderThreadRuntime renderThread;
        private readonly WorkerPool workerPool;
        private readonly IEngineDiagnosticsSink? diagnostics;
        private Action? runtimeShutdown;
        private Action? runtimeCompletion;
        private Action? runtimeDisposal;
        private int lifecycleDisposeStarted;
        private int updateCallbackObserved;
        private int renderCallbackObserved;
        private long platformRenderCallbackSequence;
        private long previousPlatformRenderTimestamp;
        private long updateCallbackSequence;
        private long previousUpdateCallbackTimestamp;
        private long resizeCallbackSequence;
        private long previousResizeCallbackTimestamp;
        private long lastResizeSequence;
        private long presentationMessageSequence;
        private Vec2I<int> previousResizeExtent;
        private bool hasPreviousResizeExtent;
        private long actualDimensionChangeCount;
        private long duplicateResizeCallbackCount;
        private int gameFrameQueuedObserved;
        private ulong presentationGeneration;
        private RenderPresentationChange? pendingPresentationChange;
        private double pendingGameDelta;
        private Vec2I<int> pendingGameExtent;
        private int renderFrameBackpressureReported;
        private long nextRenderTimestamp;
        private double renderHz;

        /// <summary>📒 <i>Shared runtime context providing timing and event services.</i></summary>
        private readonly EngineContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🩷 Lifecycle dispatcher responsible for registering and executing engine systems.</summary>
        public EngineLifecycle Lifecycle { get; }

        internal void ConfigureGameThread(
            Action initializeGame,
            Action<PlatformInputEvent> applyInputEvent,
            Action<WindowSettingsChange> applyWindowSettings,
            Action processGameBoundary)
            => gameThread.Configure(
                initializeGame,
                applyInputEvent,
                applyWindowSettings,
                processGameBoundary);

        internal void StartGameThread() => gameThread.Start();

        internal void StartWorkerPool() => workerPool.Start();

        internal void ConfigureRenderThread(
            Action<RenderPresentationChange> applyPresentationChange,
            Action disposeRenderResources)
        {
            renderThread.BindPresentationHandler(applyPresentationChange);
            renderThread.Configure(disposeRenderResources);
        }

        internal void StartRenderThread() => renderThread.Start();

        internal void StartRenderRuntime() => renderThread.StartRuntime();

        internal void ConfigureRenderRate(double hz)
        {
            if (double.IsNaN(hz) || double.IsInfinity(hz) || hz < 0)
                throw new ArgumentOutOfRangeException(nameof(hz));
            renderHz = hz;
        }

        internal bool PostPlatformInputEvent(PlatformInputEvent inputEvent)
            => gameThread.PostInputEvent(inputEvent);

        internal bool PostWindowConfiguration(WindowSettingsChange change)
            => gameThread.PostWindowConfiguration(change);

        internal void WakeGameThread() => gameThread.WakeGameThread();

        internal void StopGameThread() => gameThread.StopAndJoin();

        internal void StopWorkerPool() => workerPool.StopAndJoin();

        internal void StopRenderThread() => renderThread.StopAndJoin();

        internal void BindRuntimeShutdown(Action runtimeShutdown)
            => this.runtimeShutdown = runtimeShutdown
                ?? throw new ArgumentNullException(nameof(runtimeShutdown));

        internal void BindRuntimeCompletion(Action runtimeCompletion)
            => this.runtimeCompletion = runtimeCompletion
                ?? throw new ArgumentNullException(nameof(runtimeCompletion));

        internal void BindRuntimeDisposal(Action runtimeDisposal)
            => this.runtimeDisposal = runtimeDisposal
                ?? throw new ArgumentNullException(nameof(runtimeDisposal));

        internal void DisposeLifecycleSystems()
        {
            if (Interlocked.Exchange(ref lifecycleDisposeStarted, 1) == 0)
                Lifecycle.DisposeAll();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 <b>Initializes a new instance</b> of the <see cref="EngineLoop"/> class.
        /// </summary>
        /// <remarks>
        ///     ⚙️ Stores the supplied runtime dependencies and creates the associated
        ///     <see cref="EngineLifecycle"/> dispatcher.
        /// </remarks>
        /// <param name="context">📒 <i>Shared runtime context providing timing and event services.</i></param>
        /// <param name="timeUpdater">⏱️ <i>Timing updater responsible for advancing runtime time state.</i></param>
        /// <param name="window">🪟 <i>Platform window abstraction providing loop callbacks.</i></param>
        /// <param name="logger">🖨️ <i>Logger used for runtime diagnostic output.</i></param>
        public EngineLoop(
            EngineContext    context,
            ITimeUpdater     timeUpdater,
            IEngineLoopWindow? window,
            WindowId windowId,
            EngineThreadingContext threading,
            WorkerPool       workerPool,
            ILogger          logger,
            IEngineDiagnosticsSink? diagnostics = null
            )
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(timeUpdater);
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(threading);
            ArgumentNullException.ThrowIfNull(workerPool);

            this.timeUpdater = timeUpdater;
            this.context     = context;
            this.window      = window;
            this.windowId    = windowId;
            this.threading   = threading;
            this.workerPool  = workerPool;
            this.diagnostics = diagnostics;

            this.logger      = logger;

            Lifecycle = new EngineLifecycle(logger);
            Lifecycle.BindThreadingContext(threading);
            gameThread = new GameThreadRuntime(threading, Lifecycle, context, timeUpdater, logger, diagnostics);
            renderThread = new RenderThreadRuntime(threading, Lifecycle, logger);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUN
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 <b>Starts</b> the engine loop by binding platform window callbacks and entering the window event loop.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         🔗 Connects the window lifecycle callbacks to their corresponding internal
        ///         engine loop handlers before starting <see cref="IWindow.Run"/>.
        ///     </para>
        ///
        ///     <para>
        ///         ⛔ <b>Main-thread only.</b>
        ///     </para>
        ///
        ///     <para>
        ///         The call remains active until the platform window loop terminates.
        ///     </para>
        /// </remarks>
        public void Run()
        {
            if (string.IsNullOrWhiteSpace(Thread.CurrentThread.Name))
                Thread.CurrentThread.Name = "TKE Platform Thread";

            threading.Start();

            var failures = new List<Exception>();
            bool runtimeShutdownComplete = false;
            bool windowRunEntered = false;
            bool windowLoopExited = false;

            try
            {
                if (window is null)
                {
                    using (threading.EnterRole(ThreadRole.Platform))
                        Lifecycle.InitializeAll();
                    return;
                }

                logger.Debug(LogCategory, LogContext,
                    "Loaded callback subscription: EngineLoop.OnLoad");
                window.Loaded += OnLoad;
                window.Updated += OnUpdate;
                window.Rendered += OnRender;
                window.Resized += OnResize;
                window.CloseRequested += OnClose;

                logger.Info(
                    LogCategory,
                    LogContext,
                    "Starting engine loop."
                );

                using (threading.EnterRole(ThreadRole.Platform))
                {
                    logger.Info(LogCategory, LogContext,
                        $"Platform runtime entered | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                    logger.Info(LogCategory, LogContext,
                        $"Platform loop entered | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                    windowRunEntered = true;
                    logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] window.Run entering");
                    window.Run();
                    windowLoopExited = true;
                    logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] window.Run returned / WindowLoopExited");
                }
            }
            catch (Exception exception)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"===== PLATFORM LOOP FAILURE =====\nThread: Platform\nManagedThreadId: {Environment.CurrentManagedThreadId}\nThreadRole: {ThreadRole.Platform}\nState: {threading.State}\nException: {exception}\nStackTrace: {exception.StackTrace}\n=================================",
                    exception);

                if (windowRunEntered)
                    windowLoopExited = true;

                failures.Add(exception);
            }
            finally
            {
                if (!windowLoopExited && windowRunEntered)
                    logger.Warn(LogCategory, LogContext,
                        "Platform window loop exited through an exception; beginning runtime finalization.");

                try
                {
                    using (threading.EnterRole(ThreadRole.Platform))
                    {
                        logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] Runtime shutdown request starting");
                        runtimeShutdown?.Invoke();
                        logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] Runtime shutdown request completed");
                    }
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }

                try
                {
                    if (runtimeCompletion is null)
                    {
                        failures.Add(new InvalidOperationException(
                            "Runtime completion was not bound before the engine loop started."));
                    }
                    else
                    {
                        logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] Runtime completion starting");
                        using (threading.EnterRole(ThreadRole.Platform))
                            runtimeCompletion();

                        runtimeShutdownComplete = true;
                        logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] RuntimeShutdownComplete");
                    }
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }

                if (runtimeShutdownComplete && runtimeDisposal is not null)
                {
                    try
                    {
                        logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] Dispose starting");
                        using (threading.EnterRole(ThreadRole.Platform))
                            runtimeDisposal();
                        logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] Dispose completed");
                    }
                    catch (Exception exception)
                    {
                        failures.Add(exception);
                    }
                }

                logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] EngineLoop.Run finalization completed");

                if (runtimeShutdownComplete)
                {
                    try
                    {
                        gameThread.Dispose();
                        renderThread.Dispose();
                        workerPool.Dispose();
                        threading.Dispose();
                    }
                    catch (Exception exception)
                    {
                        failures.Add(exception);
                    }
                }
                else
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        "Runtime completion was not proven; runtime-owned synchronization resources remain undisposed.");
                }
            }

            if (failures.Count == 1)
                ExceptionDispatchInfo.Capture(failures[0]).Throw();

            if (failures.Count > 1)
                throw new AggregateException("Engine loop shutdown failed.", failures);

            logger.Info(LogCategory, LogContext, "[SHUTDOWN TRACE] EngineLoop.Run returning");
        }

        /// <summary>Requests shutdown of this loop's associated window only.</summary>
        public void Close() => window?.Close();

        internal void RequirePlatformOwnerThread()
            => threading.RequireRoleOwnerThread(ThreadRole.Platform);

        // ════════════════════════════════════════════════════════════════════════════════
        // ONLOAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 <b>Handles</b> the window load phase by preparing runtime timing and initializing lifecycle systems.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Invoked when the native window and graphics context are ready.
        ///     </para>
        ///
        ///     <para>
        ///         🪟 Centers the platform window before resetting the runtime timing state.
        ///     </para>
        ///
        ///     <para>
        ///         🩷 Initializes all systems registered with <see cref="Lifecycle"/>
        ///         before normal frame processing begins.
        ///     </para>
        /// </remarks>
        private void OnLoad()
        {
            if (threading.CancellationToken.IsCancellationRequested)
                return;

            using IDisposable platformScope = threading.EnterRole(ThreadRole.Platform);
            logger.Info(LogCategory, LogContext,
                $"Platform Loaded callback entered: EngineLoop.OnLoad | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

            window!.ProcessPlatformCommands();

            logger.Info(
                LogCategory,
                LogContext,
                "Initializing TKingEngine loop."
            );

            // ═══ Center the window before initialization
            window!.TryCenter();

            // Platform-bound input and graphics resources initialize on their current owner.
            Lifecycle.InitializeAll();
            renderThread.StartRuntime();
            gameThread.StartRuntime(window.ClientExtent);

            logger.Info(
                LogCategory,
                LogContext,
                "TKingEngine is fully Complete."
            );
            logger.Info(LogCategory, LogContext,
                $"Platform Loaded callback completed: EngineLoop.OnLoad | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ONUPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⏱️ <b>Processes</b> the current update frame and dispatches the runtime lifecycle phases.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         ⚙️ Advances the runtime timing state through <see cref="ITimeUpdater.BeginFrame"/>,
        ///         then dispatches the pre-tick and tick phases using the current variable delta time.
        ///     </para>
        ///
        ///     <para>
        ///         ⏱️ Consumes the available fixed simulation ticks and dispatches
        ///         <see cref="EngineLifecycle.FixedTickUpdate"/> for each consumed tick.
        ///     </para>
        ///
        ///     <para>
        ///         🔄 Completes the update cycle by dispatching the post-tick phase.
        ///     </para>
        /// </remarks>
        /// <param name="deltatime">⌛ <i>Elapsed delta time in seconds since the previous update frame.</i></param>
        private void OnUpdate(double deltatime)
        {
            long callbackSequence = Interlocked.Increment(ref updateCallbackSequence);
            long callbackStart = Stopwatch.GetTimestamp();
            double callbackIntervalMs = previousUpdateCallbackTimestamp == 0
                ? double.NaN
                : Stopwatch.GetElapsedTime(previousUpdateCallbackTimestamp, callbackStart).TotalMilliseconds;
            previousUpdateCallbackTimestamp = callbackStart;
            gameThread.ThrowIfFailed();
            renderThread.ThrowIfFailed();

            if (threading.CancellationToken.IsCancellationRequested)
                return;

            if (Interlocked.Exchange(ref updateCallbackObserved, 1) == 0)
                logger.Info(LogCategory, LogContext,
                    $"FIRST PLATFORM UPDATE | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

            using (threading.EnterRole(ThreadRole.Platform))
            {
                window!.ProcessPlatformCommands();

                pendingGameDelta += deltatime;
                pendingGameExtent = window.ClientExtent;

                window.PollPlatformInput();

                GameUpdateWriteResult result = gameThread.PostUpdate(
                    pendingGameDelta,
                    pendingGameExtent,
                    Volatile.Read(ref lastResizeSequence));
                if (result == GameUpdateWriteResult.Stopping)
                {
                    logger.Warn(LogCategory, LogContext,
                        $"Game Frame: Stopping | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                    pendingGameDelta = 0;
                    return;
                }

                if (result == GameUpdateWriteResult.Backpressure)
                    return;

                if (result == GameUpdateWriteResult.Failed)
                {
                    logger.Error(LogCategory.Core, LogContext,
                        $"Game Frame: Failed | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                    throw new InvalidOperationException("The Game frame boundary failed.");
                }

                pendingGameDelta = 0;

                logger.Debug(LogCategory.Core, LogContext,
                    $"DIAGNOSTIC PLATFORM UPDATE CALLBACK | Sequence={callbackSequence} | " +
                    $"IntervalMs={(double.IsNaN(callbackIntervalMs) ? "n/a" : callbackIntervalMs.ToString("F3"))} | " +
                    $"DurationMs={Stopwatch.GetElapsedTime(callbackStart).TotalMilliseconds:F3} | " +
                    $"DeltaTime={deltatime:F6} | ResizeSequence={Volatile.Read(ref lastResizeSequence)} | " +
                    $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}");
                Vec2I<int> updateExtent = window.ClientExtent;
                diagnostics?.PublishPlatform(
                    callbackSequence,
                    callbackIntervalMs,
                    Stopwatch.GetElapsedTime(callbackStart).TotalMilliseconds,
                    Volatile.Read(ref platformRenderCallbackSequence),
                    double.NaN,
                    double.NaN,
                    Volatile.Read(ref lastResizeSequence),
                    (uint)Math.Max(0, updateExtent.X),
                    (uint)Math.Max(0, updateExtent.Y));

                if (Interlocked.Exchange(ref gameFrameQueuedObserved, 1) == 0)
                    logger.Info(LogCategory, LogContext,
                        $"FIRST GAME FRAME QUEUED BY PLATFORM | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ONRENDER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖥️ <b>Builds</b> the current <see cref="FrameContext"/> and dispatches the render phase.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         📋 Creates a frame context from the current runtime timing state,
        ///         including the frame identifier, variable delta time, interpolation alpha,
        ///         and framebuffer dimensions.
        ///     </para>
        ///
        ///     <para>
        ///         🔄 The resulting <see cref="FrameContext"/> is supplied to all systems
        ///         registered for the render phase.
        ///     </para>
        /// </remarks>
        /// <param name="delta">⌛ <i>Elapsed time reported by the window render callback since the previous render frame.</i></param>
        private void OnRender(double delta)
        {
            if (renderHz > 0)
            {
                long now = Stopwatch.GetTimestamp();
                long interval = (long)(Stopwatch.Frequency / renderHz);
                long due = Volatile.Read(ref nextRenderTimestamp);
                if (due != 0 && now < due)
                    return;
                Volatile.Write(ref nextRenderTimestamp, now + Math.Max(1, interval));
            }

            long callbackSequence = Interlocked.Increment(ref platformRenderCallbackSequence);
            long callbackStart = Stopwatch.GetTimestamp();
            double callbackIntervalMs = previousPlatformRenderTimestamp == 0
                ? double.NaN
                : Stopwatch.GetElapsedTime(previousPlatformRenderTimestamp, callbackStart).TotalMilliseconds;
            previousPlatformRenderTimestamp = callbackStart;

            gameThread.ThrowIfFailed();

            if (Interlocked.Exchange(ref renderCallbackObserved, 1) == 0)
            {
                logger.Info(
                    LogCategory,
                    LogContext,
                    "First platform render callback observed.");
            }

            if (threading.CancellationToken.IsCancellationRequested)
                return;

            using (threading.EnterRole(ThreadRole.Platform))
            {
                logger.Debug(LogCategory, LogContext,
                    $"Platform Render callback entered | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                window!.ProcessPlatformCommands();
                TryPostPendingPresentationChange();

                RenderMessageWriteResult result = renderThread.PostFrame(
                    callbackSequence,
                    Volatile.Read(ref lastResizeSequence));
                if (result == RenderMessageWriteResult.Stopping)
                {
                    logger.Warn(LogCategory, LogContext,
                        $"Render frame rejected because the Render runtime is stopping | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                }
                else if (result == RenderMessageWriteResult.Full)
                {
                    if (Interlocked.Exchange(ref renderFrameBackpressureReported, 1) == 0)
                        logger.Warn(LogCategory, LogContext,
                            $"Render Frame: Backpressure; frame retained for a later transfer | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                }
                else
                {
                    Interlocked.Exchange(ref renderFrameBackpressureReported, 0);
                }

                logger.Trace(LogCategory.Core, LogContext,
                    $"DIAGNOSTIC PLATFORM RENDER CALLBACK | Sequence={callbackSequence} | " +
                    $"IntervalMs={(double.IsNaN(callbackIntervalMs) ? "n/a" : callbackIntervalMs.ToString("F3"))} | " +
                     $"DurationMs={Stopwatch.GetElapsedTime(callbackStart).TotalMilliseconds:F3} | " +
                     $"ResizeSequence={Volatile.Read(ref lastResizeSequence)} | " +
                    $"FrameTransferResult={result} | Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | " +
                    $"ThreadId={Environment.CurrentManagedThreadId}");
                Vec2I<int> renderExtent = window.ClientExtent;
                diagnostics?.PublishPlatform(
                    Volatile.Read(ref updateCallbackSequence),
                    double.NaN,
                    double.NaN,
                    callbackSequence,
                    callbackIntervalMs,
                    Stopwatch.GetElapsedTime(callbackStart).TotalMilliseconds,
                    Volatile.Read(ref lastResizeSequence),
                    (uint)Math.Max(0, renderExtent.X),
                    (uint)Math.Max(0, renderExtent.Y));
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ONRESIZE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎆 <b>Publishes</b> a window resize event containing the new window dimensions.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         📦 Converts the supplied window dimensions into a <see cref="WindowResizedEvent"/>
        ///         and publishes it through the runtime event bus.
        ///     </para>
        ///
        ///     <para>
        ///         🔗 Decouples the platform window resize callback from consumers of the resize notification.
        ///     </para>
        /// </remarks>
        /// <param name="size">📐 <i>New window dimensions in pixels.</i></param>
        private void OnResize(Vec2I<int> size)
        {
            if (threading.CancellationToken.IsCancellationRequested)
                return;

            using IDisposable roleScope = threading.EnterRole(ThreadRole.Platform);

            long resizeSequence = Interlocked.Increment(ref resizeCallbackSequence);
            long callbackStart = Stopwatch.GetTimestamp();
            double callbackIntervalMs = previousResizeCallbackTimestamp == 0
                ? double.NaN
                : Stopwatch.GetElapsedTime(previousResizeCallbackTimestamp, callbackStart).TotalMilliseconds;
            previousResizeCallbackTimestamp = callbackStart;
            Volatile.Write(ref lastResizeSequence, resizeSequence);
            bool dimensionsChanged = !hasPreviousResizeExtent || previousResizeExtent != size;
            if (dimensionsChanged)
                Interlocked.Increment(ref actualDimensionChangeCount);
            else
                Interlocked.Increment(ref duplicateResizeCallbackCount);
            previousResizeExtent = size;
            hasPreviousResizeExtent = true;
            long messageSequence = Interlocked.Increment(ref presentationMessageSequence);

            ulong generation = unchecked(++presentationGeneration);
            pendingPresentationChange = new RenderPresentationChange(
                    size,
                    window!.IsMinimized,
                    generation)
            {
                DiagnosticResizeCallbackSequence = resizeSequence,
                DiagnosticMessageSequence = messageSequence,
                DiagnosticDimensionsChanged = dimensionsChanged,
                DiagnosticTimestamp = callbackStart
            };
            TryPostPendingPresentationChange();

            context.Events.Publish(
                new WindowChangedEvent
                {
                    WindowId = windowId,
                    ClientExtent = size,
                    IsMinimized = window!.IsMinimized
                });

            logger.Debug(
                LogCategory,
                LogContext,
                $"DIAGNOSTIC RESIZE CALLBACK | Timestamp={callbackStart} | Sequence={resizeSequence} | " +
                $"DimensionsChanged={dimensionsChanged} | ActualDimensionChanges={Volatile.Read(ref actualDimensionChangeCount)} | " +
                $"DuplicateCallbacks={Volatile.Read(ref duplicateResizeCallbackCount)} | PresentationMessageSequence={messageSequence} | " +
                $"Generation={generation} | IntervalMs={(double.IsNaN(callbackIntervalMs) ? "n/a" : callbackIntervalMs.ToString("F3"))} | " +
                $"DurationMs={Stopwatch.GetElapsedTime(callbackStart).TotalMilliseconds:F3} | Width={size.X} | Height={size.Y} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
            );
        }

        private void TryPostPendingPresentationChange()
        {
            if (pendingPresentationChange is not RenderPresentationChange change)
                return;

            RenderMessageWriteResult result = renderThread.PostPresentationChange(change);
            logger.Trace(LogCategory.Core, LogContext,
                $"DIAGNOSTIC PRESENTATION TRANSPORT | Timestamp={Stopwatch.GetTimestamp()} | " +
                $"MessageSequence={change.DiagnosticMessageSequence} | ResizeCallbackSequence={change.DiagnosticResizeCallbackSequence} | " +
                $"Generation={change.Generation} | Width={change.Extent.X} | Height={change.Extent.Y} | " +
                $"DimensionsChanged={change.DiagnosticDimensionsChanged} | Result={result} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}");
            if (result == RenderMessageWriteResult.Accepted ||
                result == RenderMessageWriteResult.Stopping)
            {
                pendingPresentationChange = null;
            }
            else
            {
                logger.Warn(LogCategory, LogContext,
                    "Presentation change deferred because the Render queue is full.");
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ONCLOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 <b>Handles</b> the engine shutdown phase by disposing registered lifecycle systems.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Invoked when the platform window issues its close signal.
        ///     </para>
        ///
        ///     <para>
        ///         🧹 Delegates shutdown to <see cref="EngineLifecycle.DisposeAll"/>,
        ///         which disposes registered systems in reverse registration order.
        ///     </para>
        /// </remarks>
        private void OnClose()
        {
            using IDisposable roleScope = threading.EnterRole(ThreadRole.Platform);
            logger.Info(LogCategory, LogContext,
                $"Platform Close callback entered | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

            logger.Info(
                LogCategory,
                LogContext,
                "TKingEngine shutdown initiated."
            );

            runtimeShutdown?.Invoke();

            logger.Info(
                LogCategory,
                LogContext,
                "TKingEngine shutdown completed."
            );
        }
    }
}
