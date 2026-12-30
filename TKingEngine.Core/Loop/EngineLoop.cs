using System.Diagnostics;
using System.Runtime.ExceptionServices;

using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Core.Time.Timing;
using TKingEngine.Internal.Input.Sink;
using TKingEngine.Internal.Window.Event;

using TKingEngine.Core.Context;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Threading;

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
    internal sealed class EngineLoop : TKingEngine.Core.Runtime.Contracts.IEngineLoopContract
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for engine loop diagnostic messages.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging category used for engine loop messages.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Core;

        /// <summary>🧭 <i>Logging context identifying the engine loop.</i></summary>
        private static readonly string      LogContext  = nameof(EngineLoop);

        /// <summary>⏱️ <i>Timing updater responsible for advancing the runtime time state.</i></summary>
        private readonly ITimeUpdater _timeUpdater;

        /// <summary>🪟 <i>Platform window abstraction providing engine loop callbacks.</i></summary>
        private readonly IEngineLoopWindow?        _window;
        private readonly WindowId                  _windowId;
        private readonly EngineThreadingContext    _threading;
        private readonly GameThreadRuntime         _gameThread;
        private readonly RenderThreadRuntime       _renderThread;
        private readonly WorkerPool                _workerPool;
        private readonly IEngineDiagnosticsSink?   _diagnostics;
        private          Action?                   _runtimeShutdown;
        private          Action?                   _runtimeCompletion;
        private          Action?                   _runtimeDisposal;
        private          int                       _lifecycleDisposeStarted;
        private          int                       _updateCallbackObserved;
        private          int                       _renderCallbackObserved;
        private          long                      _platformRenderCallbackSequence;
        private          long                      _previousPlatformRenderTimestamp;
        private          long                      _updateCallbackSequence;
        private          long                      _previousUpdateCallbackTimestamp;
        private          long                      _lastPlatformDiagnosticsTimestamp;
        private          long                      _resizeCallbackSequence;
        private          long                      _previousResizeCallbackTimestamp;
        private          long                      _lastResizeSequence;
        private          long                      _presentationMessageSequence;
        private          Vec2I<int>                _previousResizeExtent;
        private          bool                      _hasPreviousResizeExtent;
        private          long                      _actualDimensionChangeCount;
        private          long                      _duplicateResizeCallbackCount;
        private          int                       _gameFrameQueuedObserved;
        private          ulong                     _presentationGeneration;
        private          RenderPresentationChange? _pendingPresentationChange;
        private          Vec2I<int>                _pendingGameExtent;
        private          double                    _renderHz;

        /// <summary>📒 <i>Shared runtime context providing timing and event services.</i></summary>
        private readonly EngineContext _context;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🩷 Lifecycle dispatcher responsible for registering and executing engine systems.</summary>
        public EngineLifecycle Lifecycle { get; }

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
            EngineContext           context,
            ITimeUpdater            timeUpdater,
            IEngineLoopWindow?      window,
            WindowId                windowId,
            EngineThreadingContext  threading,
            WorkerPool              workerPool,
            ILogger                 logger,
            IEngineDiagnosticsSink? diagnostics = null
            )
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(timeUpdater);
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(threading);
            ArgumentNullException.ThrowIfNull(workerPool);

            this._timeUpdater = timeUpdater;
            this._context     = context;
            this._window      = window;
            this._windowId    = windowId;
            this._threading   = threading;
            this._workerPool  = workerPool;
            this._diagnostics = diagnostics;

            this._logger      = logger;

            Lifecycle = new EngineLifecycle(logger);
            Lifecycle.BindThreadingContext(threading);
            _gameThread   = new GameThreadRuntime(
                threading,
                Lifecycle,
                context,
                timeUpdater,
                logger,
                diagnostics,
                workerPool
                );
            _renderThread = new RenderThreadRuntime(
                threading,
                Lifecycle,
                logger,
                diagnostics
                );
        }

        public void ConfigureGameThread(
            Action                       initializeGame,
            Action<PlatformInputEvent>   applyInputEvent,
            Action<WindowSettingsChange> applyWindowSettings,
            Action                       processGameBoundary
            )
            => _gameThread.Configure(
                initializeGame,
                applyInputEvent,
                applyWindowSettings,
                processGameBoundary
                );

        public void StartGameThread() => _gameThread.Start();

        public void StartWorkerPool() => _workerPool.Start();

        public void ConfigureRenderThread(
            Action<RenderPresentationChange> applyPresentationChange,
            Action                           disposeRenderResources
            )
        {
            _renderThread.BindPresentationHandler(applyPresentationChange);
            _renderThread.Configure(disposeRenderResources);
        }

        public void StartRenderThread() => _renderThread.Start();

        internal void StartRenderRuntime() => _renderThread.StartRuntime();

        public void ConfigureRenderRate(double hz)
        {
            if (double.IsNaN(hz) || double.IsInfinity(hz) || hz < 0)
                throw new ArgumentOutOfRangeException(nameof(hz));

            _renderHz = hz;
            _renderThread.ConfigureRate(hz);
        }

        public bool PostPlatformInputEvent(PlatformInputEvent inputEvent)
            => _gameThread.PostInputEvent(inputEvent);

        public bool PostWindowConfiguration(WindowSettingsChange change)
            => _gameThread.PostWindowConfiguration(change);

        public void WakeGameThread() => _gameThread.WakeGameThread();

        public bool PostGameAction(Action action)
            => _gameThread.Post(action);

        public void StopGameThread() => _gameThread.StopAndJoin();

        public void StopWorkerPool() => _workerPool.StopAndJoin();

        public void StopRenderThread() => _renderThread.StopAndJoin();

        public void BindRuntimeShutdown(Action runtimeShutdown)
            => this._runtimeShutdown = runtimeShutdown
                ?? throw new ArgumentNullException(nameof(runtimeShutdown));

        public void BindRuntimeCompletion(Action runtimeCompletion)
            => this._runtimeCompletion = runtimeCompletion
                ?? throw new ArgumentNullException(nameof(runtimeCompletion));

        public void BindRuntimeDisposal(Action runtimeDisposal)
            => this._runtimeDisposal = runtimeDisposal
                ?? throw new ArgumentNullException(nameof(runtimeDisposal));

        public void DisposeLifecycleSystems()
        {
            if (Interlocked.Exchange(ref _lifecycleDisposeStarted, 1) == 0)
                Lifecycle.DisposeAll();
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

            _threading.Start();

            var failures = new List<Exception>();
            bool runtimeShutdownComplete = false;
            bool windowRunEntered = false;
            bool windowLoopExited = false;

            try
            {
                if (_window is null)
                {
                    using (_threading.EnterRole(ThreadRole.Platform))
                        Lifecycle.InitializeAll();

                    return;
                }

                _logger.Debug(LogCategory, LogContext,
                    "Loaded callback subscription: EngineLoop.OnLoad"
                );
                _window.Loaded += OnLoad;
                _window.Updated += OnUpdate;
                _window.Rendered += OnRender;
                _window.Resized += OnResize;
                _window.CloseRequested += OnClose;

                _logger.Info(
                    LogCategory,
                    LogContext,
                    "Starting engine loop."
                    );

                using (_threading.EnterRole(ThreadRole.Platform))
                {
                    _logger.Info(LogCategory, LogContext,
                        $"Platform runtime entered | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                    );
                    _logger.Info(LogCategory, LogContext,
                        $"Platform loop entered | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                    );
                    windowRunEntered = true;
                    _logger.Info(
                        LogCategory,
                        LogContext,
                        "[SHUTDOWN TRACE] window.Run entering"
                        );
                    _window.Run();
                    windowLoopExited = true;
                    _logger.Info(
                        LogCategory,
                        LogContext,
                        "[SHUTDOWN TRACE] window.Run returned / WindowLoopExited"
                        );
                }
            }

            catch (Exception exception)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"===== PLATFORM LOOP FAILURE =====\nThread: Platform\nManagedThreadId: {Environment.CurrentManagedThreadId}\nThreadRole: {ThreadRole.Platform}\nState: {_threading.State}\nException: {exception}\nStackTrace: {exception.StackTrace}\n=================================",
                    exception
                    );

                if (windowRunEntered)
                    windowLoopExited = true;

                failures.Add(exception);
            }

            finally
            {
                if (!windowLoopExited && windowRunEntered)
                    _logger.Warn(LogCategory, LogContext,
                        "Platform window loop exited through an exception; beginning runtime finalization."
                    );

                try
                {
                    using (_threading.EnterRole(ThreadRole.Platform))
                    {
                        _logger.Info(
                            LogCategory,
                            LogContext,
                            "[SHUTDOWN TRACE] Runtime shutdown request starting"
                            );
                        _runtimeShutdown?.Invoke();
                        _logger.Info(
                            LogCategory,
                            LogContext,
                            "[SHUTDOWN TRACE] Runtime shutdown request completed"
                            );
                    }
                }

                catch (Exception exception)
                {
                    failures.Add(exception);
                }

                try
                {
                    if (_runtimeCompletion is null)
                    {
                        failures.Add(new InvalidOperationException(
                            "Runtime completion was not bound before the engine loop started."
                            )
                        );
                    }

                    else
                    {
                        _logger.Info(
                            LogCategory,
                            LogContext,
                            "[SHUTDOWN TRACE] Runtime completion starting"
                            );
                        using (_threading.EnterRole(ThreadRole.Platform))
                            _runtimeCompletion();

                        runtimeShutdownComplete = true;
                        _logger.Info(
                            LogCategory,
                            LogContext,
                            "[SHUTDOWN TRACE] RuntimeShutdownComplete"
                            );
                    }
                }

                catch (Exception exception)
                {
                    failures.Add(exception);
                }

                if (runtimeShutdownComplete && _runtimeDisposal is not null)
                {
                    try
                    {
                        _logger.Info(
                            LogCategory,
                            LogContext,
                            "[SHUTDOWN TRACE] Dispose starting"
                            );
                        using (_threading.EnterRole(ThreadRole.Platform))
                            _runtimeDisposal();
                        _logger.Info(
                            LogCategory,
                            LogContext,
                            "[SHUTDOWN TRACE] Dispose completed"
                            );
                    }

                    catch (Exception exception)
                    {
                        failures.Add(exception);
                    }
                }

                _logger.Info(
                    LogCategory,
                    LogContext,
                    "[SHUTDOWN TRACE] EngineLoop.Run finalization completed"
                    );

                if (runtimeShutdownComplete)
                {
                    try
                    {
                        _gameThread.Dispose();
                        _renderThread.Dispose();
                        _workerPool.Dispose();
                        _threading.Dispose();
                    }

                    catch (Exception exception)
                    {
                        failures.Add(exception);
                    }
                }

                else
                {
                    _logger.Error(
                        LogCategory,
                        LogContext,
                        "Runtime completion was not proven; runtime-owned synchronization resources remain undisposed."
                        );
                }
            }

            if (failures.Count == 1)
                ExceptionDispatchInfo.Capture(failures[0]).Throw();

            if (failures.Count > 1)
                throw new AggregateException(
                    "Engine loop shutdown failed.",
                    failures
                    );

            _logger.Info(
                LogCategory,
                LogContext,
                "[SHUTDOWN TRACE] EngineLoop.Run returning"
                );
        }

        /// <summary>Requests shutdown of this loop's associated window only.</summary>
        public void Close() => _window?.Close();

        internal void RequirePlatformOwnerThread()
            => _threading.RequireRoleOwnerThread(ThreadRole.Platform);

        TKingEngine.Core.Runtime.Contracts.IEngineLoopLifecycleContract TKingEngine.Core.Runtime.Contracts.IEngineLoopContract.Lifecycle => Lifecycle;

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
            if (_threading.CancellationToken.IsCancellationRequested)
                return;

            using IDisposable platformScope = _threading.EnterRole(ThreadRole.Platform);
            _logger.Info(LogCategory, LogContext,
                $"Platform Loaded callback entered: EngineLoop.OnLoad | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
            );

            _window!.ProcessPlatformCommands();

            _logger.Info(
                LogCategory,
                LogContext,
                "Initializing TKingEngine loop."
                );

            // ═══ Center the window before initialization
            _window!.TryCenter();

            // Platform-bound input and graphics resources initialize on their current owner.
            Lifecycle.InitializeAll();
            _renderThread.StartRuntime();
            _gameThread.StartRuntime(_window.ClientExtent);

            _logger.Info(
                LogCategory,
                LogContext,
                "TKingEngine is fully Complete."
                );
            _logger.Info(LogCategory, LogContext,
                $"Platform Loaded callback completed: EngineLoop.OnLoad | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
            );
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
            long callbackSequence = Interlocked.Increment(ref _updateCallbackSequence);
            long callbackStart = Stopwatch.GetTimestamp();
            double callbackIntervalMs = _previousUpdateCallbackTimestamp == 0
                ? double.NaN
                : Stopwatch.GetElapsedTime(_previousUpdateCallbackTimestamp, callbackStart).TotalMilliseconds;
            _previousUpdateCallbackTimestamp = callbackStart;
            _gameThread.ThrowIfFailed();
            _renderThread.ThrowIfFailed();

            if (_threading.CancellationToken.IsCancellationRequested)
                return;

            if (Interlocked.Exchange(ref _updateCallbackObserved, 1) == 0)
                _logger.Info(LogCategory, LogContext,
                    $"FIRST PLATFORM UPDATE | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );

            using (_threading.EnterRole(ThreadRole.Platform))
            {
                _window!.ProcessPlatformCommands();

                _pendingGameExtent = _window.ClientExtent;

                _window.PollPlatformInput();

                GameUpdateWriteResult result = _gameThread.PostUpdate(
                    deltatime,
                    _pendingGameExtent,
                    Volatile.Read(ref _lastResizeSequence)
                    );
                if (result == GameUpdateWriteResult.Stopping)
                {
                    _logger.Warn(LogCategory, LogContext,
                        $"Game Frame: Stopping | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                    );

                    return;
                }

                if (result == GameUpdateWriteResult.Backpressure)
                    return;

                if (result == GameUpdateWriteResult.Failed)
                {
                    _logger.Error(LogCategory.Core, LogContext,
                        $"Game Frame: Failed | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                    );
                    throw new InvalidOperationException(
                        "The Game frame boundary failed."
                        );
                }

                Vec2I<int> updateExtent = _window.ClientExtent;
                PublishPlatformDiagnostics(
                    callbackSequence,
                    callbackIntervalMs,
                    Stopwatch.GetElapsedTime(callbackStart).TotalMilliseconds,
                    Volatile.Read(ref _platformRenderCallbackSequence),
                    double.NaN,
                    double.NaN,
                    Volatile.Read(ref _lastResizeSequence),
                    (uint)Math.Max(0, updateExtent.X),
                    (uint)Math.Max(0, updateExtent.Y)
                    );

                if (Interlocked.Exchange(ref _gameFrameQueuedObserved, 1) == 0)
                    _logger.Info(LogCategory, LogContext,
                        $"FIRST GAME FRAME QUEUED BY PLATFORM | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                    );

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
            long callbackSequence = Interlocked.Increment(ref _platformRenderCallbackSequence);
            long callbackStart = Stopwatch.GetTimestamp();
            double callbackIntervalMs = _previousPlatformRenderTimestamp == 0
                ? double.NaN
                : Stopwatch.GetElapsedTime(_previousPlatformRenderTimestamp, callbackStart).TotalMilliseconds;
            _previousPlatformRenderTimestamp = callbackStart;

            _gameThread.ThrowIfFailed();

            if (Interlocked.Exchange(ref _renderCallbackObserved, 1) == 0)
            {
                _logger.Info(
                    LogCategory,
                    LogContext,
                    "First platform render callback observed."
                    );
            }

            if (_threading.CancellationToken.IsCancellationRequested)
                return;

            using (_threading.EnterRole(ThreadRole.Platform))
            {
                _window!.ProcessPlatformCommands();
                TryPostPendingPresentationChange();
                Vec2I<int> renderExtent = _window.ClientExtent;
                PublishPlatformDiagnostics(
                    Volatile.Read(ref _updateCallbackSequence),
                    double.NaN,
                    double.NaN,
                    callbackSequence,
                    callbackIntervalMs,
                    Stopwatch.GetElapsedTime(callbackStart).TotalMilliseconds,
                    Volatile.Read(ref _lastResizeSequence),
                    (uint)Math.Max(0, renderExtent.X),
                    (uint)Math.Max(0, renderExtent.Y)
                    );
            }
        }

        private void PublishPlatformDiagnostics(
            long   updateCallbackSequence,
            double updateIntervalMs,
            double updateDurationMs,
            long   renderCallbackSequence,
            double renderIntervalMs,
            double renderDurationMs,
            long   resizeSequence,
            uint   width,
            uint   height
            )
        {
            if (_diagnostics is null)
                return;

            long now = Stopwatch.GetTimestamp();
            long previous = Volatile.Read(ref _lastPlatformDiagnosticsTimestamp);
            if (previous != 0 && Stopwatch.GetElapsedTime(previous, now).TotalMilliseconds < 1000d / 60d)
                return;

            Volatile.Write(ref _lastPlatformDiagnosticsTimestamp, now);
            _diagnostics.PublishPlatform(
                updateCallbackSequence,
                updateIntervalMs,
                updateDurationMs,
                renderCallbackSequence,
                renderIntervalMs,
                renderDurationMs,
                resizeSequence,
                width,
                height
                );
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
            if (_threading.CancellationToken.IsCancellationRequested)
                return;

            using IDisposable roleScope = _threading.EnterRole(ThreadRole.Platform);

            long resizeSequence = Interlocked.Increment(ref _resizeCallbackSequence);
            long callbackStart = Stopwatch.GetTimestamp();
            double callbackIntervalMs = _previousResizeCallbackTimestamp == 0
                ? double.NaN
                : Stopwatch.GetElapsedTime(_previousResizeCallbackTimestamp, callbackStart).TotalMilliseconds;
            _previousResizeCallbackTimestamp = callbackStart;
            Volatile.Write(ref _lastResizeSequence, resizeSequence);
            bool dimensionsChanged = !_hasPreviousResizeExtent || _previousResizeExtent != size;
            if (dimensionsChanged)
                Interlocked.Increment(ref _actualDimensionChangeCount);
            else
                Interlocked.Increment(ref _duplicateResizeCallbackCount);
            _previousResizeExtent = size;
            _hasPreviousResizeExtent = true;
            long messageSequence = Interlocked.Increment(ref _presentationMessageSequence);

            ulong generation = unchecked(++_presentationGeneration);
            _pendingPresentationChange = new RenderPresentationChange(
                    size,
                    _window!.IsMinimized,
                    generation
                    )
            {
                DiagnosticResizeCallbackSequence = resizeSequence,
                DiagnosticMessageSequence = messageSequence,
                DiagnosticDimensionsChanged = dimensionsChanged,
                DiagnosticTimestamp = callbackStart
            };
            TryPostPendingPresentationChange();

            _context.Events.Publish(
                new WindowChangedEvent
                {
                    WindowId = _windowId,
                    ClientExtent = size,
                    IsMinimized = _window!.IsMinimized
                }
                );

            _logger.Debug(
                LogCategory,
                LogContext,
                $"DIAGNOSTIC RESIZE CALLBACK | Timestamp={callbackStart} | Sequence={resizeSequence} | " +
                $"DimensionsChanged={dimensionsChanged} | ActualDimensionChanges={Volatile.Read(ref _actualDimensionChangeCount)} | " +
                $"DuplicateCallbacks={Volatile.Read(ref _duplicateResizeCallbackCount)} | PresentationMessageSequence={messageSequence} | " +
                $"Generation={generation} | IntervalMs={(double.IsNaN(callbackIntervalMs) ? "n/a" : callbackIntervalMs.ToString("F3"))} | " +
                $"DurationMs={Stopwatch.GetElapsedTime(callbackStart).TotalMilliseconds:F3} | Width={size.X} | Height={size.Y} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
                );
        }

        private void TryPostPendingPresentationChange()
        {
            if (_pendingPresentationChange is not RenderPresentationChange change)
                return;

            RenderMessageWriteResult result = _renderThread.PostPresentationChange(change);
            _logger.Trace(LogCategory.Core, LogContext,
                $"DIAGNOSTIC PRESENTATION TRANSPORT | Timestamp={Stopwatch.GetTimestamp()} | " +
                $"MessageSequence={change.DiagnosticMessageSequence} | ResizeCallbackSequence={change.DiagnosticResizeCallbackSequence} | " +
                $"Generation={change.Generation} | Width={change.Extent.X} | Height={change.Extent.Y} | " +
                $"DimensionsChanged={change.DiagnosticDimensionsChanged} | Result={result} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
            );
            if (result == RenderMessageWriteResult.Accepted ||
                result == RenderMessageWriteResult.Stopping)
            {
                _pendingPresentationChange = null;
            }

            else
            {
                _logger.Warn(LogCategory, LogContext,
                    "Presentation change deferred because the Render queue is full."
                );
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
            using IDisposable roleScope = _threading.EnterRole(ThreadRole.Platform);
            _logger.Info(LogCategory, LogContext,
                $"Platform Close callback entered | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
            );

            _logger.Info(
                LogCategory,
                LogContext,
                "TKingEngine shutdown initiated."
                );

            _runtimeShutdown?.Invoke();

            _logger.Info(
                LogCategory,
                LogContext,
                "TKingEngine shutdown completed."
                );
        }
    }
}
