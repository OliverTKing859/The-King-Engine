using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Threading.Channels;

using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Core.Time.Timing;
using TKingEngine.Internal.Input.Sink;

using TKingEngine.Core.Context;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Threading;

namespace TKingEngine.Core.Loop;

/// <summary>Runs Game-owned lifecycle work on one engine-owned Game OS thread.</summary>
internal sealed class GameThreadRuntime : IDisposable
{
    private const int MessageCapacity = 16_384;

    private readonly IEngineThreadingContext       _threading;
    private readonly EngineLifecycle               _lifecycle;
    private readonly EngineContext                 _engineContext;
    private readonly ITimeUpdater                  _timeUpdater;
    private readonly ILogger                       _logger;
    private readonly IEngineDiagnosticsSink?       _diagnostics;
    private readonly WorkerPool?                   _workerPool;
    private readonly Channel<GameThreadMessage>    _messages =
        Channel.CreateBounded<GameThreadMessage>(new BoundedChannelOptions(MessageCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        }
        );
    private readonly Channel<InputThreadMessage>   _inputMessages =
        Channel.CreateUnbounded<InputThreadMessage>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        }
        );
    private readonly AutoResetEvent                _wake = new(false);
    private readonly object                        _frameScheduleGate = new();
    private readonly ManualResetEventSlim          _initialized = new(false);
    private readonly ManualResetEventSlim          _runtimeStarted = new(false);
    private readonly ManualResetEventSlim          _stopped = new(false);
    private readonly CancellationTokenRegistration _cancellationRegistration;
    private readonly MonotonicTickScheduler        _tickScheduler = new();

    private Thread?                       _thread;
    private Action?                       _initializeGame;
    private Action<PlatformInputEvent>?   _applyInputEvent;
    private Action<WindowSettingsChange>? _applyWindowSettings;
    private Action?                       _processGameBoundary;
    private Vec2I<int>                    _initialExtent;
    private FrameContextSnapshot?         _latestFrame;
    private ExceptionDispatchInfo?        _failure;
    private int                           _state = (int)ThreadingLifecycleState.Created;
    private int                           _firstFramePublished;
    private int                           _firstFrameProcessed;
    private int                           _firstFrameQueued;
    private long                          _inputSequence;
    private long                          _lastAppliedInputSequence;
    private long                          _lastAppliedInputTimestamp;
    private uint                          _pendingUpdateWidth;
    private uint                          _pendingUpdateHeight;
    private long                          _pendingResizeSequence;
    private long                          _previousGameFrameStartTimestamp;
    private double                        _configuredGameHz;

    public ThreadingLifecycleState State
        => (ThreadingLifecycleState)Volatile.Read(ref _state);

    public FrameContextSnapshot? LatestFrame
        => Volatile.Read(ref _latestFrame);

    public bool IsStopped => _stopped.IsSet;

    public GameThreadRuntime(
        IEngineThreadingContext threading,
        EngineLifecycle         lifecycle,
        EngineContext           engineContext,
        ITimeUpdater            timeUpdater,
        ILogger                 logger,
        IEngineDiagnosticsSink? diagnostics = null,
        WorkerPool?             workerPool = null
        )
    {
        this._threading     = threading     ?? throw new ArgumentNullException(nameof(threading));
        this._lifecycle     = lifecycle     ?? throw new ArgumentNullException(nameof(lifecycle));
        this._engineContext = engineContext ?? throw new ArgumentNullException(nameof(engineContext));
        this._timeUpdater   = timeUpdater   ?? throw new ArgumentNullException(nameof(timeUpdater));
        this._logger        = logger        ?? throw new ArgumentNullException(nameof(logger));
        this._diagnostics   = diagnostics;
        this._workerPool    = workerPool;

        _cancellationRegistration = threading.CancellationToken.Register(() =>
        {
            _runtimeStarted.Set();
            _wake.Set();
        }
        );
    }

    public void WaitForStopped() => _stopped.Wait();

    public void Configure(
        Action                       initializeGame,
        Action<PlatformInputEvent>   applyInputEvent,
        Action<WindowSettingsChange> applyWindowSettings,
        Action                       processGameBoundary
        )
    {
        if (State != ThreadingLifecycleState.Created)
            throw new InvalidOperationException(
                $"Cannot configure Game runtime in state {State}."
                );

        this._initializeGame = initializeGame ?? throw new ArgumentNullException(nameof(initializeGame));
        this._applyInputEvent = applyInputEvent ?? throw new ArgumentNullException(nameof(applyInputEvent));
        this._applyWindowSettings = applyWindowSettings ?? throw new ArgumentNullException(nameof(applyWindowSettings));
        this._processGameBoundary = processGameBoundary ?? throw new ArgumentNullException(nameof(processGameBoundary));
    }

    public void Start()
    {
        if (_initializeGame is null || _applyInputEvent is null || _applyWindowSettings is null || _processGameBoundary is null)
            throw new InvalidOperationException(
                "Game runtime callbacks must be configured before starting."
                );

        if (Interlocked.CompareExchange(
                ref _state,
                (int)ThreadingLifecycleState.Starting,
                (int)ThreadingLifecycleState.Created
                )
            != (int)ThreadingLifecycleState.Created)
        {
            throw new InvalidOperationException(
                $"Cannot start Game runtime in state {State}."
                );
        }

        _thread = new Thread(Run)
        {
            IsBackground = false,
            Name = "TKE Game Thread"
        };
        _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game thread created | Name={_thread.Name} | Id={_thread.ManagedThreadId} | Role={ThreadRole.Game}"
        );
        _thread.Start();
        _logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game waiting for initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
        _initialized.Wait();
        _logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game finished waiting for initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
        ThrowIfFailed();
    }

    public void StartRuntime(Vec2I<int> clientExtent)
    {
        _threading.RequireRole(ThreadRole.Platform);
        _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game runtime start requested | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
        _initialExtent = clientExtent;
        lock (_frameScheduleGate)
        {
            _pendingUpdateWidth = (uint)Math.Max(0, clientExtent.X);
            _pendingUpdateHeight = (uint)Math.Max(0, clientExtent.Y);
            _pendingResizeSequence = 0;
        }
        _configuredGameHz = 1d / _engineContext.FixedTime.FixedDeltaTime;
        _tickScheduler.ConfigureRate(_configuredGameHz);
        _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game scheduler configured | ConfiguredGameHz={_configuredGameHz:F3} | FixedDeltaTime={_engineContext.FixedTime.FixedDeltaTime:F6}"
        );

        if (Interlocked.CompareExchange(
                ref _state,
                (int)ThreadingLifecycleState.Running,
                (int)ThreadingLifecycleState.Starting
                )
            != (int)ThreadingLifecycleState.Starting)
        {
            ThrowIfFailed();
            throw new InvalidOperationException(
                $"Cannot start Game runtime phase in state {State}."
                );
        }

        _runtimeStarted.Set();
        _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game runtime started / runtime signal set | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
    }

    public GameUpdateWriteResult PostUpdate(
        double     deltaTime,
        Vec2I<int> clientExtent,
        long       resizeSequence = 0
        )
    {
        _threading.RequireRole(ThreadRole.Platform);

        if (_threading.CancellationToken.IsCancellationRequested)
            return GameUpdateWriteResult.Stopping;

        if (State != ThreadingLifecycleState.Running)
            return GameUpdateWriteResult.Stopping;

        lock (_frameScheduleGate)
        {
            _pendingUpdateWidth = (uint)Math.Max(0, clientExtent.X);
            _pendingUpdateHeight = (uint)Math.Max(0, clientExtent.Y);
            _pendingResizeSequence = resizeSequence;
        }

        if (Interlocked.Exchange(ref _firstFrameQueued, 1) == 0)
            _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"FIRST GAME FRAME QUEUED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
            );

        return GameUpdateWriteResult.Accepted;
    }

    public bool PostInputEvent(PlatformInputEvent inputEvent)
    {
        _threading.RequireRole(ThreadRole.Platform);

        long sequence = Interlocked.Increment(ref _inputSequence);
        bool queued = !_threading.CancellationToken.IsCancellationRequested
            && _inputMessages.Writer.TryWrite(new InputThreadMessage(
                inputEvent,
                sequence,
                Stopwatch.GetTimestamp()
                )
            );

        if (!queued)
            _logger.Warn(LogCategory.Core, nameof(GameThreadRuntime),
                $"Game input transport write failed/stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
            );

        return queued;
    }

    /// <summary>Posts an immutable window-config candidate from a non-Game producer.</summary>
    public bool PostWindowConfiguration(WindowSettingsChange change)
    {
        bool queued = !_threading.CancellationToken.IsCancellationRequested
            && _messages.Writer.TryWrite(GameThreadMessage.ForWindowConfiguration(change));

        if (!queued)
            _logger.Warn(LogCategory.Core, nameof(GameThreadRuntime),
                $"Game configuration queue write failed/full/stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
            );

        return queued;
    }

    /// <summary>Queues work for execution on the engine-owned Game thread.</summary>
    public bool Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        bool queued = !_threading.CancellationToken.IsCancellationRequested
            && _messages.Writer.TryWrite(GameThreadMessage.ForAction(action));
        if (queued)
            _wake.Set();

        return queued;
    }

    public void WakeGameThread() => _wake.Set();

    public void StopAndJoin()
    {
        Thread? gameThread = _thread;
        if (gameThread is null)
            return;

        if (ReferenceEquals(Thread.CurrentThread, gameThread))
            throw new InvalidOperationException(
                "The Game thread cannot synchronously join itself."
                );

        _threading.BeginShutdown();

        while (true)
        {
            ThreadingLifecycleState current = State;
            if (current is ThreadingLifecycleState.Stopped or ThreadingLifecycleState.Disposed)
                break;

            if (current == ThreadingLifecycleState.Stopping ||
                Interlocked.CompareExchange(
                    ref _state,
                    (int)ThreadingLifecycleState.Stopping,
                    (int)current
                    )
                == (int)current)
            {
                break;
            }
        }

        _runtimeStarted.Set();
        _wake.Set();
        _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"[SHUTDOWN TRACE] Game Join starting | State={State} | IsAlive={gameThread.IsAlive} | ThreadId={gameThread.ManagedThreadId}"
        );
        gameThread.Join();
        _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"[SHUTDOWN TRACE] Game Join completed | State={State} | IsAlive={gameThread.IsAlive} | ThreadId={gameThread.ManagedThreadId}"
        );

        if (!_stopped.IsSet)
            throw new InvalidOperationException(
                "The Game thread joined without reporting completion."
                );
    }

    public void ThrowIfFailed()
        => Volatile.Read(ref _failure)?.Throw();

    public void Dispose()
    {
        StopAndJoin();
        _messages.Writer.TryComplete();
        _inputMessages.Writer.TryComplete();

        while (_messages.Reader.TryRead(out _))
        {
        }
        while (_inputMessages.Reader.TryRead(out _))
        {
        }

        _cancellationRegistration.Dispose();
        _initialized.Dispose();
        _runtimeStarted.Dispose();
        _stopped.Dispose();
        _wake.Dispose();
        Volatile.Write(ref _state, (int)ThreadingLifecycleState.Disposed);
    }

    private void Run()
    {
        try
        {
            using (_threading.EnterRole(ThreadRole.Game))
            {
                _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game thread entered Run | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );
                _timeUpdater.Reset();
                _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game initialization START | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );
                _initializeGame!();
                _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game initialization COMPLETE | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );
                _initialized.Set();
                _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game initialized signal set | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );

                _logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game waiting for runtime/cancellation | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );
                WaitHandle.WaitAny([
                    _runtimeStarted.WaitHandle,
                    _threading.CancellationToken.WaitHandle
                ]
                );
                _logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game finished waiting for runtime/cancellation | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );

                if (_threading.CancellationToken.IsCancellationRequested)
                    return;

                _processGameBoundary!();
                DrainInputMessages();
                _workerPool?.DispatchResults();
                PublishInitialFrame();

                while (!_threading.CancellationToken.IsCancellationRequested)
                {
                    if (!_tickScheduler.WaitForNextTick(_threading.CancellationToken, out double waitDurationMs))
                        break;

                    _processGameBoundary!();
                    DrainInputMessages();
                    _workerPool?.DispatchResults();

                    while (_messages.Reader.TryRead(out GameThreadMessage message))
                    {
                        if (_threading.CancellationToken.IsCancellationRequested)
                            break;

                        Dispatch(message);
                        DrainInputMessages();
                    }

                    ProcessPendingFrame(waitDurationMs);
                    _tickScheduler.CompleteTick();
                }
            }
        }

        catch (Exception exception)
        {
            Interlocked.CompareExchange(
                ref _failure,
                ExceptionDispatchInfo.Capture(exception),
                null
                );

            _logger.Error(
                LogCategory.Core,
                nameof(GameThreadRuntime),
                $"===== ENGINE THREAD FAILURE =====\nThread: Game\nManagedThreadId: {Environment.CurrentManagedThreadId}\nThreadRole: {ThreadRole.Game}\nState: {State}\nException: {exception}\nStackTrace: {exception.StackTrace}\n=================================",
                exception
                );

            try
            {
                _threading.BeginShutdown();
            }

            catch (Exception cancellationFailure)
            {
                _logger.Error(
                    LogCategory.Core,
                    nameof(GameThreadRuntime),
                    "Game thread failed and cancellation signaling also failed.",
                    cancellationFailure
                    );
            }
        }

        finally
        {
            _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"Game thread stopping | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Game}"
            );
            _initialized.Set();
            _wake.Set();
            Volatile.Write(ref _state, (int)ThreadingLifecycleState.Stopped);
            _stopped.Set();
            _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"Game thread stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Game}"
            );
        }
    }

    private void Dispatch(GameThreadMessage message)
    {
        switch (message.Kind)
        {
            case GameThreadMessageKind.WindowConfiguration:
                _applyWindowSettings!(message.WindowSettings);
                return;

            case GameThreadMessageKind.Action:
                message.Action!();
                return;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(message),
                    message.Kind,
                    "Unknown Game thread message."
                    );
        }
    }

    private void DrainInputMessages()
    {
        while (_inputMessages.Reader.TryRead(out InputThreadMessage input))
        {
            Volatile.Write(ref _lastAppliedInputSequence, input.Sequence);
            Volatile.Write(ref _lastAppliedInputTimestamp, input.Timestamp);
            _applyInputEvent!(input.Event);
        }
    }

    private void ProcessPendingFrame(double waitDurationMs)
    {
        uint width;
        uint height;
        long resizeSequence;

        lock (_frameScheduleGate)
        {
            width = _pendingUpdateWidth;
            height = _pendingUpdateHeight;
            resizeSequence = _pendingResizeSequence;
        }

        long frameStart = Stopwatch.GetTimestamp();
        double deltaTime = _previousGameFrameStartTimestamp == 0
            ? _engineContext.FixedTime.FixedDeltaTime
            : Stopwatch.GetElapsedTime(_previousGameFrameStartTimestamp, frameStart).TotalSeconds;
        ProcessFrame(
            deltaTime,
            width,
            height,
            resizeSequence,
            waitDurationMs
            );
    }

    private void ProcessFrame(
        double deltaTime,
        uint   width,
        uint   height,
        long   resizeSequence,
        double waitDurationMs
        )
    {
        long frameStart = Stopwatch.GetTimestamp();
        double frameIntervalMs = _previousGameFrameStartTimestamp == 0
            ? double.NaN
            : Stopwatch.GetElapsedTime(_previousGameFrameStartTimestamp, frameStart).TotalMilliseconds;
        _previousGameFrameStartTimestamp = frameStart;
        _timeUpdater.BeginFrame(deltaTime);
        long currentUpdateSequence = checked((long)_engineContext.FrameTime.UpdateSequence);
        double tick = _engineContext.Time.DeltaTime;

        _lifecycle.PreTickUpdate(tick);
        _lifecycle.TickUpdate(tick);

        int fixedTicks = _engineContext.FixedTime.ConsumeFixedTicks();
        for (int i = 0; i < fixedTicks; i++)
            _lifecycle.FixedTickUpdate(_engineContext.FixedTime.FixedDeltaTime);

        _lifecycle.PostTickUpdate(tick);

        long inputSequence = Volatile.Read(ref _lastAppliedInputSequence);
        double inputAgeMs = Volatile.Read(ref _lastAppliedInputTimestamp) is long timestamp && timestamp != 0
            ? Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds
            : double.NaN;

        FrameContext frame = new()
        {
            UpdateSequence = _engineContext.FrameTime.UpdateSequence,
            DeltaTime = _engineContext.Time.DeltaTime,
            Alpha = _engineContext.FixedTime.GetInterpolationAlpha(),
            Width = width,
            Height = height
        };
        frame.DiagnosticUpdateSequence = currentUpdateSequence;
        frame.DiagnosticInputSequence = inputSequence;
        frame.DiagnosticResizeSequence = resizeSequence;

        _lifecycle.PrepareFrame(frame);
        _diagnostics?.PublishGame(
            currentUpdateSequence,
            deltaTime,
            Stopwatch.GetElapsedTime(frameStart).TotalMilliseconds,
            inputSequence,
            inputAgeMs,
            resizeSequence,
            frameIntervalMs,
            waitDurationMs
            );
        Volatile.Write(ref _latestFrame, FrameContextSnapshot.Capture(frame));
        if (Interlocked.Exchange(ref _firstFrameProcessed, 1) == 0)
            _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"FIRST GAME FRAME PROCESSED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
            );
    }

    private void PublishInitialFrame()
    {
        FrameContext frame = new()
        {
            UpdateSequence = _engineContext.FrameTime.UpdateSequence,
            DeltaTime = _engineContext.Time.DeltaTime,
            Alpha = _engineContext.FixedTime.GetInterpolationAlpha(),
            Width = (uint)Math.Max(0, _initialExtent.X),
            Height = (uint)Math.Max(0, _initialExtent.Y)
        };
        frame.DiagnosticUpdateSequence = 0;
        frame.DiagnosticInputSequence = Volatile.Read(ref _lastAppliedInputSequence);

        _lifecycle.PrepareFrame(frame);
        Volatile.Write(ref _latestFrame, FrameContextSnapshot.Capture(frame));
        if (Interlocked.Exchange(ref _firstFramePublished, 1) == 0)
            _logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"FIRST GAME FRAME PUBLISHED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
            );
    }

    private enum GameThreadMessageKind
    {
        WindowConfiguration,
        Action
    }

    private readonly record struct GameThreadMessage(
        GameThreadMessageKind Kind,
        WindowSettingsChange  WindowSettings
        )
    {
        public static GameThreadMessage ForWindowConfiguration(WindowSettingsChange settings)
            => new(GameThreadMessageKind.WindowConfiguration, settings);

        public static GameThreadMessage ForAction(Action action)
            => new(GameThreadMessageKind.Action, default, action);

        public Action? Action { get; }

        private GameThreadMessage(
            GameThreadMessageKind kind,
            WindowSettingsChange  settings,
            Action?               action = null
            )
            : this(kind, settings)
        {
            Kind           = kind;
            WindowSettings = settings;
            Action         = action;
        }
    }

    private readonly record struct InputThreadMessage(
        PlatformInputEvent Event,
        long               Sequence,
        long               Timestamp
        );
}

internal enum GameUpdateWriteResult
{
    Accepted,
    Backpressure,
    Stopping,
    Failed
}
