using System.Runtime.ExceptionServices;
using System.Diagnostics;
using System.Threading.Channels;

using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Core.Context;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Time.Timing;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Core.Loop;

/// <summary>Runs Game-owned lifecycle work on one engine-owned Game OS thread.</summary>
internal sealed class GameThreadRuntime : IDisposable
{
    private const int MessageCapacity = 16_384;

    private readonly IEngineThreadingContext threading;
    private readonly EngineLifecycle lifecycle;
    private readonly EngineContext engineContext;
    private readonly ITimeUpdater timeUpdater;
    private readonly ILogger logger;
    private readonly IEngineDiagnosticsSink? diagnostics;
    private readonly Channel<GameThreadMessage> messages =
        Channel.CreateBounded<GameThreadMessage>(new BoundedChannelOptions(MessageCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    private readonly Channel<InputThreadMessage> inputMessages =
        Channel.CreateUnbounded<InputThreadMessage>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    private readonly AutoResetEvent wake = new(false);
    private readonly object frameScheduleGate = new();
    private readonly ManualResetEventSlim initialized = new(false);
    private readonly ManualResetEventSlim runtimeStarted = new(false);
    private readonly ManualResetEventSlim stopped = new(false);
    private readonly CancellationTokenRegistration cancellationRegistration;

    private Thread? thread;
    private Action? initializeGame;
    private Action<PlatformInputEvent>? applyInputEvent;
    private Action<WindowSettingsChange>? applyWindowSettings;
    private Action? processGameBoundary;
    private Vec2I<int> initialExtent;
    private FrameContextSnapshot? latestFrame;
    private ExceptionDispatchInfo? failure;
    private int state = (int)ThreadingLifecycleState.Created;
    private int firstFramePublished;
    private int firstFrameProcessed;
    private int firstFrameQueued;
    private long inputSequence;
    private long lastAppliedInputSequence;
    private long lastAppliedInputTimestamp;
    private double pendingUpdateDelta;
    private uint pendingUpdateWidth;
    private uint pendingUpdateHeight;
    private long pendingUpdateCount;
    private long pendingResizeSequence;
    private long previousDiagnosticInputSequence = -1;
    private long previousGameFrameStartTimestamp;

    public GameThreadRuntime(
        IEngineThreadingContext threading,
        EngineLifecycle lifecycle,
        EngineContext engineContext,
        ITimeUpdater timeUpdater,
        ILogger logger,
        IEngineDiagnosticsSink? diagnostics = null)
    {
        this.threading = threading ?? throw new ArgumentNullException(nameof(threading));
        this.lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
        this.engineContext = engineContext ?? throw new ArgumentNullException(nameof(engineContext));
        this.timeUpdater = timeUpdater ?? throw new ArgumentNullException(nameof(timeUpdater));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.diagnostics = diagnostics;

        cancellationRegistration = threading.CancellationToken.Register(() =>
        {
            runtimeStarted.Set();
            wake.Set();
        });
    }

    public ThreadingLifecycleState State
        => (ThreadingLifecycleState)Volatile.Read(ref state);

    public FrameContextSnapshot? LatestFrame
        => Volatile.Read(ref latestFrame);

    public bool IsStopped => stopped.IsSet;

    public void WaitForStopped() => stopped.Wait();

    public void Configure(
        Action initializeGame,
        Action<PlatformInputEvent> applyInputEvent,
        Action<WindowSettingsChange> applyWindowSettings,
        Action processGameBoundary)
    {
        if (State != ThreadingLifecycleState.Created)
            throw new InvalidOperationException($"Cannot configure Game runtime in state {State}.");

        this.initializeGame = initializeGame ?? throw new ArgumentNullException(nameof(initializeGame));
        this.applyInputEvent = applyInputEvent ?? throw new ArgumentNullException(nameof(applyInputEvent));
        this.applyWindowSettings = applyWindowSettings ?? throw new ArgumentNullException(nameof(applyWindowSettings));
        this.processGameBoundary = processGameBoundary ?? throw new ArgumentNullException(nameof(processGameBoundary));
    }

    public void Start()
    {
        if (initializeGame is null || applyInputEvent is null || applyWindowSettings is null || processGameBoundary is null)
            throw new InvalidOperationException("Game runtime callbacks must be configured before starting.");

        if (Interlocked.CompareExchange(
                ref state,
                (int)ThreadingLifecycleState.Starting,
                (int)ThreadingLifecycleState.Created)
            != (int)ThreadingLifecycleState.Created)
        {
            throw new InvalidOperationException($"Cannot start Game runtime in state {State}.");
        }

        thread = new Thread(Run)
        {
            IsBackground = false,
            Name = "TKE Game Thread"
        };
        logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game thread created | Name={thread.Name} | Id={thread.ManagedThreadId} | Role={ThreadRole.Game}");
        thread.Start();
        logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game waiting for initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        initialized.Wait();
        logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game finished waiting for initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        ThrowIfFailed();
    }

    public void StartRuntime(Vec2I<int> clientExtent)
    {
        threading.RequireRole(ThreadRole.Platform);
        logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game runtime start requested | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        initialExtent = clientExtent;

        if (Interlocked.CompareExchange(
                ref state,
                (int)ThreadingLifecycleState.Running,
                (int)ThreadingLifecycleState.Starting)
            != (int)ThreadingLifecycleState.Starting)
        {
            ThrowIfFailed();
            throw new InvalidOperationException($"Cannot start Game runtime phase in state {State}.");
        }

        runtimeStarted.Set();
        logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"Game runtime started / runtime signal set | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
    }

    public GameUpdateWriteResult PostUpdate(double deltaTime, Vec2I<int> clientExtent, long resizeSequence = 0)
    {
        threading.RequireRole(ThreadRole.Platform);

        if (threading.CancellationToken.IsCancellationRequested)
            return GameUpdateWriteResult.Stopping;

        if (State != ThreadingLifecycleState.Running)
            return GameUpdateWriteResult.Stopping;

        lock (frameScheduleGate)
        {
            pendingUpdateDelta += Math.Max(0, deltaTime);
            pendingUpdateWidth = (uint)Math.Max(0, clientExtent.X);
            pendingUpdateHeight = (uint)Math.Max(0, clientExtent.Y);
            pendingResizeSequence = resizeSequence;
            pendingUpdateCount++;
        }

        if (Interlocked.Exchange(ref firstFrameQueued, 1) == 0)
            logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"FIRST GAME FRAME QUEUED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        wake.Set();
        return GameUpdateWriteResult.Accepted;
    }

    public bool PostInputEvent(PlatformInputEvent inputEvent)
    {
        threading.RequireRole(ThreadRole.Platform);

        long sequence = Interlocked.Increment(ref inputSequence);
        bool queued = !threading.CancellationToken.IsCancellationRequested
            && inputMessages.Writer.TryWrite(new InputThreadMessage(
                inputEvent,
                sequence,
                Stopwatch.GetTimestamp()));

        if (queued)
            wake.Set();
        else
            logger.Warn(LogCategory.Core, nameof(GameThreadRuntime),
                $"Game input transport write failed/stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

        return queued;
    }

    /// <summary>Posts an immutable window-config candidate from a non-Game producer.</summary>
    public bool PostWindowConfiguration(WindowSettingsChange change)
    {
        bool queued = !threading.CancellationToken.IsCancellationRequested
            && messages.Writer.TryWrite(GameThreadMessage.ForWindowConfiguration(change));

        if (queued)
            wake.Set();
        else
            logger.Warn(LogCategory.Core, nameof(GameThreadRuntime),
                $"Game configuration queue write failed/full/stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

        return queued;
    }

    public void WakeGameThread() => wake.Set();

    public void WakeGameBoundary() => wake.Set();

    public void StopAndJoin()
    {
        Thread? gameThread = thread;
        if (gameThread is null)
            return;

        if (ReferenceEquals(Thread.CurrentThread, gameThread))
            throw new InvalidOperationException("The Game thread cannot synchronously join itself.");

        threading.BeginShutdown();

        while (true)
        {
            ThreadingLifecycleState current = State;
            if (current is ThreadingLifecycleState.Stopped or ThreadingLifecycleState.Disposed)
                break;

            if (current == ThreadingLifecycleState.Stopping ||
                Interlocked.CompareExchange(
                    ref state,
                    (int)ThreadingLifecycleState.Stopping,
                    (int)current)
                == (int)current)
            {
                break;
            }
        }

        runtimeStarted.Set();
        wake.Set();
        logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"[SHUTDOWN TRACE] Game Join starting | State={State} | IsAlive={gameThread.IsAlive} | ThreadId={gameThread.ManagedThreadId}");
        gameThread.Join();
        logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"[SHUTDOWN TRACE] Game Join completed | State={State} | IsAlive={gameThread.IsAlive} | ThreadId={gameThread.ManagedThreadId}");

        if (!stopped.IsSet)
            throw new InvalidOperationException("The Game thread joined without reporting completion.");
    }

    public void ThrowIfFailed()
        => Volatile.Read(ref failure)?.Throw();

    public void Dispose()
    {
        StopAndJoin();
        messages.Writer.TryComplete();
        inputMessages.Writer.TryComplete();

        while (messages.Reader.TryRead(out _)) { }
        while (inputMessages.Reader.TryRead(out _)) { }

        cancellationRegistration.Dispose();
        initialized.Dispose();
        runtimeStarted.Dispose();
        stopped.Dispose();
        wake.Dispose();
        Volatile.Write(ref state, (int)ThreadingLifecycleState.Disposed);
    }

    private void Run()
    {
        try
        {
            using (threading.EnterRole(ThreadRole.Game))
            {
                logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game thread entered Run | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                timeUpdater.Reset();
                logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game initialization START | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                initializeGame!();
                logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game initialization COMPLETE | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                initialized.Set();
                logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game initialized signal set | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

                logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game waiting for runtime/cancellation | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                WaitHandle.WaitAny([
                    runtimeStarted.WaitHandle,
                    threading.CancellationToken.WaitHandle
                ]);
                logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
                    $"Game finished waiting for runtime/cancellation | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

                if (threading.CancellationToken.IsCancellationRequested)
                    return;

                processGameBoundary!();
                DrainInputMessages();
                PublishInitialFrame();
                ProcessPendingFrame();

                while (!threading.CancellationToken.IsCancellationRequested)
                {
                    logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
                        $"Game thread entering wait | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                    wake.WaitOne();
                    logger.Debug(LogCategory.Core, nameof(GameThreadRuntime),
                        $"Game thread awakened | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

                    if (threading.CancellationToken.IsCancellationRequested)
                        break;

                    processGameBoundary!();
                    DrainInputMessages();

                    while (messages.Reader.TryRead(out GameThreadMessage message))
                    {
                        if (threading.CancellationToken.IsCancellationRequested)
                            break;

                        Dispatch(message);
                        DrainInputMessages();
                    }

                    ProcessPendingFrame();
                }
            }
        }
        catch (Exception exception)
        {
            Interlocked.CompareExchange(
                ref failure,
                ExceptionDispatchInfo.Capture(exception),
                null);

            logger.Error(
                LogCategory.Core,
                nameof(GameThreadRuntime),
                $"===== ENGINE THREAD FAILURE =====\nThread: Game\nManagedThreadId: {Environment.CurrentManagedThreadId}\nThreadRole: {ThreadRole.Game}\nState: {State}\nException: {exception}\nStackTrace: {exception.StackTrace}\n=================================",
                exception);

            try
            {
                threading.BeginShutdown();
            }
            catch (Exception cancellationFailure)
            {
                logger.Error(
                    LogCategory.Core,
                    nameof(GameThreadRuntime),
                    "Game thread failed and cancellation signaling also failed.",
                    cancellationFailure);
            }
        }
        finally
        {
            logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"Game thread stopping | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Game}");
            initialized.Set();
            wake.Set();
            Volatile.Write(ref state, (int)ThreadingLifecycleState.Stopped);
            stopped.Set();
            logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"Game thread stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Game}");
        }
    }

    private void Dispatch(GameThreadMessage message)
    {
        switch (message.Kind)
        {
            case GameThreadMessageKind.WindowConfiguration:
                applyWindowSettings!(message.WindowSettings);
                return;

            default:
                throw new ArgumentOutOfRangeException(nameof(message), message.Kind, "Unknown Game thread message.");
        }
    }

    private void DrainInputMessages()
    {
        while (inputMessages.Reader.TryRead(out InputThreadMessage input))
        {
            Volatile.Write(ref lastAppliedInputSequence, input.Sequence);
            Volatile.Write(ref lastAppliedInputTimestamp, input.Timestamp);
            logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"DIAGNOSTIC INPUT APPLIED | Sequence={input.Sequence} | " +
                $"AgeMs={Stopwatch.GetElapsedTime(input.Timestamp).TotalMilliseconds:F3} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}");
            applyInputEvent!(input.Event);
        }
    }

    private void ProcessPendingFrame()
    {
        double deltaTime;
        uint width;
        uint height;
        long mergedUpdateCount;
        long resizeSequence;

        lock (frameScheduleGate)
        {
            if (pendingUpdateCount == 0)
                return;

            deltaTime = pendingUpdateDelta;
            width = pendingUpdateWidth;
            height = pendingUpdateHeight;
            mergedUpdateCount = pendingUpdateCount;
            resizeSequence = pendingResizeSequence;
            pendingUpdateDelta = 0;
            pendingUpdateCount = 0;
        }

        logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"DIAGNOSTIC GAME UPDATE SCHEDULE | MergedUpdateCount={mergedUpdateCount} | " +
            $"DeltaTime={deltaTime:F6} | Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | " +
            $"ThreadId={Environment.CurrentManagedThreadId}");
        ProcessFrame(deltaTime, width, height, resizeSequence);
    }

    private void ProcessFrame(double deltaTime, uint width, uint height, long resizeSequence)
    {
        long frameStart = Stopwatch.GetTimestamp();
        double frameIntervalMs = previousGameFrameStartTimestamp == 0
            ? double.NaN
            : Stopwatch.GetElapsedTime(previousGameFrameStartTimestamp, frameStart).TotalMilliseconds;
        previousGameFrameStartTimestamp = frameStart;
        timeUpdater.BeginFrame(deltaTime);
        long currentUpdateSequence = checked((long)engineContext.FrameTime.UpdateSequence);
        double tick = engineContext.Time.DeltaTime;

        lifecycle.PreTickUpdate(tick);
        lifecycle.TickUpdate(tick);

        int fixedTicks = engineContext.FixedTime.ConsumeFixedTicks();
        for (int i = 0; i < fixedTicks; i++)
            lifecycle.FixedTickUpdate(engineContext.FixedTime.FixedDeltaTime);

        lifecycle.PostTickUpdate(tick);

        long inputSequence = Volatile.Read(ref lastAppliedInputSequence);
        bool inputSequenceChanged = inputSequence != previousDiagnosticInputSequence;
        double inputAgeMs = Volatile.Read(ref lastAppliedInputTimestamp) is long timestamp && timestamp != 0
            ? Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds
            : double.NaN;

        FrameContext frame = new()
        {
            UpdateSequence = engineContext.FrameTime.UpdateSequence,
            DeltaTime = engineContext.Time.DeltaTime,
            Alpha = engineContext.FixedTime.GetInterpolationAlpha(),
            Width = width,
            Height = height
        };
        frame.DiagnosticUpdateSequence = currentUpdateSequence;
        frame.DiagnosticInputSequence = inputSequence;
        frame.DiagnosticResizeSequence = resizeSequence;

        lifecycle.PrepareFrame(frame);
        logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"DIAGNOSTIC GAME UPDATE | UpdateSequence={currentUpdateSequence} | " +
            $"LastInputSequence={inputSequence} | PreviousInputSequence={previousDiagnosticInputSequence} | " +
            $"InputSequenceChanged={inputSequenceChanged} | InputAgeMs={(double.IsNaN(inputAgeMs) ? "n/a" : inputAgeMs.ToString("F3"))} | " +
             $"DeltaTime={deltaTime:F6} | GameFrameIntervalMs={(double.IsNaN(frameIntervalMs) ? "n/a" : frameIntervalMs.ToString("F3"))} | " +
             $"ResizeSequence={resizeSequence} | FixedDeltaTime={engineContext.FixedTime.FixedDeltaTime:F6} | " +
             $"TotalTime={engineContext.Time.TotalTime:F6} | " +
            $"WaitDurationMs=n/a | Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | " +
            $"ThreadId={Environment.CurrentManagedThreadId}");
        diagnostics?.PublishGame(
            currentUpdateSequence,
            deltaTime,
            Stopwatch.GetElapsedTime(frameStart).TotalMilliseconds,
            inputSequence,
            inputAgeMs,
            resizeSequence);
        previousDiagnosticInputSequence = inputSequence;
        Volatile.Write(ref latestFrame, FrameContextSnapshot.Capture(frame));
        logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
            $"DIAGNOSTIC GAME UPDATE COMPLETE | UpdateSequence={currentUpdateSequence} | " +
            $"DurationMs={Stopwatch.GetElapsedTime(frameStart).TotalMilliseconds:F3} | " +
            $"ManagedMemory={GC.GetTotalMemory(false)} | Gen0={GC.CollectionCount(0)} | Gen1={GC.CollectionCount(1)} | Gen2={GC.CollectionCount(2)}");
        if (Interlocked.Exchange(ref firstFrameProcessed, 1) == 0)
            logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"FIRST GAME FRAME PROCESSED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
    }

    private void PublishInitialFrame()
    {
        FrameContext frame = new()
        {
            UpdateSequence = engineContext.FrameTime.UpdateSequence,
            DeltaTime = engineContext.Time.DeltaTime,
            Alpha = engineContext.FixedTime.GetInterpolationAlpha(),
            Width = (uint)Math.Max(0, initialExtent.X),
            Height = (uint)Math.Max(0, initialExtent.Y)
        };
        frame.DiagnosticUpdateSequence = 0;
        frame.DiagnosticInputSequence = Volatile.Read(ref lastAppliedInputSequence);

        lifecycle.PrepareFrame(frame);
        Volatile.Write(ref latestFrame, FrameContextSnapshot.Capture(frame));
        if (Interlocked.Exchange(ref firstFramePublished, 1) == 0)
            logger.Trace(LogCategory.Core, nameof(GameThreadRuntime),
                $"FIRST GAME FRAME PUBLISHED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
    }

    private enum GameThreadMessageKind
    {
        WindowConfiguration
    }

    private readonly record struct GameThreadMessage(
        GameThreadMessageKind Kind,
        WindowSettingsChange WindowSettings)
    {
        public static GameThreadMessage ForWindowConfiguration(WindowSettingsChange settings)
            => new(GameThreadMessageKind.WindowConfiguration, settings);
    }

    private readonly record struct InputThreadMessage(
        PlatformInputEvent Event,
        long Sequence,
        long Timestamp);
}

internal enum GameUpdateWriteResult
{
    Accepted,
    Backpressure,
    Stopping,
    Failed
}
