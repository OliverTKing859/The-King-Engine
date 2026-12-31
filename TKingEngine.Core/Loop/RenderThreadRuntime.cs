using System.Diagnostics;
using System.Runtime.ExceptionServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Threading;

namespace TKingEngine.Core.Loop;

/// <summary>Owns the physical Render execution context and all Render-owned lifecycle work.</summary>
internal sealed class RenderThreadRuntime : IDisposable
{
    private const int MessageCapacity = 256;

    private readonly IEngineThreadingContext            _threading;
    private readonly EngineLifecycle                    _lifecycle;
    private readonly ILogger                            _logger;
    private readonly IEngineDiagnosticsSink?            _diagnostics;
    private readonly BoundedMessageQueue<RenderMessage> _messages;
    private readonly ManualResetEventSlim               _initialized = new(false);
    private readonly ManualResetEventSlim               _runtimeStarted = new(false);
    private readonly ManualResetEventSlim               _renderInitialized = new(false);
    private readonly ManualResetEventSlim               _stopped = new(false);
    private readonly AutoResetEvent                     _wake = new(false);
    private readonly MonotonicTickScheduler             _tickScheduler = new();
    private readonly object                             _presentationGate = new();
    private readonly CancellationTokenRegistration      _cancellationRegistration;

    private Thread?                   _thread;
    private Action?                   _disposeRenderResources;
    private ExceptionDispatchInfo?    _failure;
    private int                       _state = (int)ThreadingLifecycleState.Created;
    private int                       _stopRequested;
    private int                       _firstFrameReceived;
    private int                       _firstFrameDispatched;
    private long                      _renderIteration;
    private long                      _previousRenderFrameTimestamp;
    private long                      _presentationDispatchSequence;
    private RenderPresentationChange? _pendingPresentationChange;
    private long                      _coalescedPresentationCount;
    private long                      _supersededPresentationCount;
    private double                    _configuredRenderHz;

    private ulong                             _lastPresentationGeneration;
    private Action<RenderPresentationChange>? _presentationChanged;

    public ThreadingLifecycleState State
        => (ThreadingLifecycleState)Volatile.Read(ref _state);

    public bool IsStopped => _stopped.IsSet;

    public RenderThreadRuntime(
        IEngineThreadingContext threading,
        EngineLifecycle         lifecycle,
        ILogger                 logger,
        IEngineDiagnosticsSink? diagnostics = null
        )
    {
        this._threading   = threading ?? throw new ArgumentNullException(nameof(threading));
        this._lifecycle   = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
        this._logger      = logger    ?? throw new ArgumentNullException(nameof(logger));
        this._diagnostics = diagnostics;

        _messages = new BoundedMessageQueue<RenderMessage>(
            threading,
            ThreadRole.Platform,
            ThreadRole.Render,
            MessageCapacity
            );

        _cancellationRegistration = threading.CancellationToken.Register(() =>
        {
            _runtimeStarted.Set();
            _wake.Set();
        }
        );
    }

    public void WaitForStopped() => _stopped.Wait();

    public void Configure(Action disposeRenderResources)
        => this._disposeRenderResources = disposeRenderResources
            ?? throw new ArgumentNullException(nameof(disposeRenderResources));

    public void ConfigureRate(double hz)
    {
        _configuredRenderHz = hz;
        _tickScheduler.ConfigureRate(hz);
        _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render scheduler configured | RendererConfiguredHz={(hz > 0 ? hz.ToString("F3") : "unlimited")} "
        );
    }

    public void Start()
    {
        if (_disposeRenderResources is null)
            throw new InvalidOperationException(
                "Render resources must be configured before starting."
                );

        if (Interlocked.CompareExchange(
                ref _state,
                (int)ThreadingLifecycleState.Starting,
                (int)ThreadingLifecycleState.Created
                )
            != (int)ThreadingLifecycleState.Created)
        {
            throw new InvalidOperationException(
                $"Cannot start Render runtime in state {State}."
                );
        }

        _thread = new Thread(Run)
        {
            IsBackground = false,
            Name = "TKE Render Thread"
        };
        _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render thread created | Name={_thread.Name} | Id={_thread.ManagedThreadId} | Role={ThreadRole.Render}"
        );
        _thread.Start();
        _logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render waiting for initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
        _initialized.Wait();
        _logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render finished waiting for initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
        ThrowIfFailed();
    }

    public void StartRuntime()
    {
        _threading.RequireRole(ThreadRole.Platform);
        _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render runtime start requested | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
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
                $"Cannot start Render runtime phase in state {State}."
                );
        }

        _runtimeStarted.Set();
        _logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render runtime start signal set | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
        _logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Platform waiting for Render initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
        _renderInitialized.Wait();
        _logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Platform finished waiting for Render initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
        ThrowIfFailed();
        _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render runtime started | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
    }

    public RenderMessageWriteResult PostPresentationChange(RenderPresentationChange change)
    {
        _threading.RequireRole(ThreadRole.Platform);

        if (_threading.CancellationToken.IsCancellationRequested ||
            State != ThreadingLifecycleState.Running)
            return RenderMessageWriteResult.Stopping;

        lock (_presentationGate)
        {
            if (_pendingPresentationChange is RenderPresentationChange pending)
            {
                if (change.Generation <= pending.Generation)
                {
                    Interlocked.Increment(ref _supersededPresentationCount);
                }

                else
                {
                    _pendingPresentationChange = change;
                    Interlocked.Increment(ref _coalescedPresentationCount);
                }
            }

            else
            {
                _pendingPresentationChange = change;
            }
        }

        _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"DIAGNOSTIC PRESENTATION STATE | MessageSequence={change.DiagnosticMessageSequence} | " +
            $"Generation={change.Generation} | Width={change.Extent.X} | Height={change.Extent.Y} | " +
            $"CoalescedPresentationCount={Volatile.Read(ref _coalescedPresentationCount)} | " +
            $"SupersededPresentationCount={Volatile.Read(ref _supersededPresentationCount)} | " +
            $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
        );
        _wake.Set();

        return RenderMessageWriteResult.Accepted;
    }

    public void StopAndJoin()
    {
        Thread? renderThread = _thread;
        if (renderThread is null)
            return;

        if (ReferenceEquals(Thread.CurrentThread, renderThread))
            throw new InvalidOperationException(
                "The Render thread cannot synchronously join itself."
                );

        _threading.BeginShutdown();

        Interlocked.Exchange(ref _stopRequested, 1);
        Interlocked.CompareExchange(
            ref _state,
            (int)ThreadingLifecycleState.Stopping,
            (int)ThreadingLifecycleState.Running
            );

        _messages.Complete();
        _logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render queue completed for shutdown | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );
        _runtimeStarted.Set();
        _wake.Set();
        _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"[SHUTDOWN TRACE] Render Join starting | State={State} | IsAlive={renderThread.IsAlive} | ThreadId={renderThread.ManagedThreadId}"
        );
        renderThread.Join();
        _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"[SHUTDOWN TRACE] Render Join completed | State={State} | IsAlive={renderThread.IsAlive} | ThreadId={renderThread.ManagedThreadId}"
        );

        if (!_stopped.IsSet)
            throw new InvalidOperationException(
                "The Render thread joined without reporting completion."
                );
    }

    public void ThrowIfFailed()
        => Volatile.Read(ref _failure)?.Throw();

    public void Dispose()
    {
        StopAndJoin();
        _cancellationRegistration.Dispose();
        _initialized.Dispose();
        _runtimeStarted.Dispose();
        _renderInitialized.Dispose();
        _stopped.Dispose();
        _wake.Dispose();
        Volatile.Write(ref _state, (int)ThreadingLifecycleState.Disposed);
    }

    public void BindPresentationHandler(Action<RenderPresentationChange> handler)
        => _presentationChanged = handler
            ?? throw new ArgumentNullException(nameof(handler));

    private enum RenderMessageKind
    {
        Frame
    }

    private readonly record struct RenderMessage(RenderMessageKind Kind)
    {
        public static RenderMessage ForFrame()
            => new(RenderMessageKind.Frame);

    }

    private void Run()
    {
        bool renderResourceInitializationStarted = false;

        try
        {
            using (_threading.EnterRole(ThreadRole.Render))
            {
                _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render thread entered Run | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );
                _initialized.Set();
                _logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render initialization wait started | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );
                WaitHandle.WaitAny([
                    _runtimeStarted.WaitHandle,
                    _threading.CancellationToken.WaitHandle
                ]
                );
                _logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render initialization wait completed | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );

                if (_threading.CancellationToken.IsCancellationRequested ||
                    Volatile.Read(ref _stopRequested) != 0)
                    return;

                _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render lifecycle initialization START | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );
                renderResourceInitializationStarted = true;
                _lifecycle.InitializeRenderAll();
                _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render lifecycle initialization COMPLETE | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );
                _renderInitialized.Set();
                _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render initialized signal set | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );

                while (!_threading.CancellationToken.IsCancellationRequested &&
                       Volatile.Read(ref _stopRequested) == 0)
                {
                    if (!_tickScheduler.WaitForNextTick(_threading.CancellationToken, out double waitDurationMs))
                        break;

                    while (_messages.TryRead(out RenderMessage message))
                    {
                        if (_threading.CancellationToken.IsCancellationRequested ||
                            Volatile.Read(ref _stopRequested) != 0)
                            break;

                        Dispatch(message);
                    }

                    DispatchLatestPresentationChange();

                    if (!_threading.CancellationToken.IsCancellationRequested &&
                        Volatile.Read(ref _stopRequested) == 0)
                    {
                        Dispatch(RenderMessage.ForFrame(), waitDurationMs);
                        _tickScheduler.CompleteTick();
                    }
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
                nameof(RenderThreadRuntime),
                $"===== ENGINE THREAD FAILURE =====\nThread: Render\nManagedThreadId: {Environment.CurrentManagedThreadId}\nThreadRole: {ThreadRole.Render}\nState: {State}\nException: {exception}\nStackTrace: {exception.StackTrace}\n=================================",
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
                    nameof(RenderThreadRuntime),
                    "Render thread failed and cancellation signaling also failed.",
                    cancellationFailure
                    );
            }

            // Render-owned resources must not be released while the Game thread
            // may still be leaving a frame that references them. The platform
            // shutdown coordinator stops Game first and then sets stopRequested
            // through StopAndJoin(), allowing this wait to complete without the
            // native window callback being blocked by the join.
            while (Volatile.Read(ref _stopRequested) == 0)
                _wake.WaitOne();
            }

        finally
        {
            _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                $"Render thread stopping | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Render}"
            );
            if (renderResourceInitializationStarted)
            {
                try
                {
                    using (_threading.EnterRole(ThreadRole.Render))
                        _disposeRenderResources!();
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
                        nameof(RenderThreadRuntime),
                        $"Render resource disposal failed | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Render}",
                        exception
                        );
                }
            }

            _initialized.Set();
            _renderInitialized.Set();
            _wake.Set();
            Volatile.Write(ref _state, (int)ThreadingLifecycleState.Stopped);
            _stopped.Set();
            _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                $"Render thread stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Render}"
            );
        }
    }

    private void Dispatch(RenderMessage message, double waitDurationMs = double.NaN)
    {
        switch (message.Kind)
        {
            case RenderMessageKind.Frame:
                long renderStart = Stopwatch.GetTimestamp();
                long iteration = Interlocked.Increment(ref _renderIteration);
                double renderIntervalMs = _previousRenderFrameTimestamp == 0
                    ? double.NaN
                    : Stopwatch.GetElapsedTime(_previousRenderFrameTimestamp, renderStart).TotalMilliseconds;
                _previousRenderFrameTimestamp = renderStart;
                if (Interlocked.Exchange(ref _firstFrameReceived, 1) == 0)
                    _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                        $"FIRST RENDER FRAME RECEIVED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                    );
                _lifecycle.Render();
                double executeDurationMs = Stopwatch.GetElapsedTime(renderStart).TotalMilliseconds;
                _diagnostics?.PublishRenderSchedule(
                    iteration,
                    renderIntervalMs,
                    waitDurationMs,
                    executeDurationMs
                    );
                if (Interlocked.Exchange(ref _firstFrameDispatched, 1) == 0)
                    _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                        $"FIRST RENDER FRAME DISPATCHED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                    );
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(message),
                    message.Kind,
                    "Unknown Render message."
                    );
        }
    }

    private void DispatchLatestPresentationChange()
    {
        RenderPresentationChange? pending;
        lock (_presentationGate)
        {
            pending = _pendingPresentationChange;
            _pendingPresentationChange = null;
        }

        if (pending is not RenderPresentationChange change ||
            change.Generation <= _lastPresentationGeneration)
            return;

        long dispatchSequence = Interlocked.Increment(ref _presentationDispatchSequence);
        _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"DIAGNOSTIC PRESENTATION DISPATCH | Timestamp={Stopwatch.GetTimestamp()} | DispatchSequence={dispatchSequence} | " +
            $"MessageSequence={change.DiagnosticMessageSequence} | ResizeCallbackSequence={change.DiagnosticResizeCallbackSequence} | " +
            $"Generation={change.Generation} | Width={change.Extent.X} | Height={change.Extent.Y} | " +
            $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
        );

        _lastPresentationGeneration = change.Generation;
        _logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"DIAGNOSTIC PRESENTATION HANDLER | Timestamp={Stopwatch.GetTimestamp()} | HandlerSequence={dispatchSequence} | " +
            $"MessageSequence={change.DiagnosticMessageSequence} | Generation={change.Generation} | " +
            $"Width={change.Extent.X} | Height={change.Extent.Y} | " +
            $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
        );
        _presentationChanged?.Invoke(change);
    }

}

internal enum RenderMessageWriteResult
{
    Accepted,
    Full,
    Stopping
}
