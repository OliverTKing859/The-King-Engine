using System.Diagnostics;
using System.Runtime.ExceptionServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Threading;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Loop;

/// <summary>Owns the physical Render execution context and all Render-owned lifecycle work.</summary>
internal sealed class RenderThreadRuntime : IDisposable
{
    private const int MessageCapacity = 256;

    private readonly IEngineThreadingContext threading;
    private readonly EngineLifecycle lifecycle;
    private readonly ILogger logger;
    private readonly IEngineDiagnosticsSink? diagnostics;
    private readonly BoundedMessageQueue<RenderMessage> messages;
    private readonly ManualResetEventSlim initialized = new(false);
    private readonly ManualResetEventSlim runtimeStarted = new(false);
    private readonly ManualResetEventSlim renderInitialized = new(false);
    private readonly ManualResetEventSlim stopped = new(false);
    private readonly AutoResetEvent wake = new(false);
    private readonly MonotonicTickScheduler tickScheduler = new();
    private readonly object presentationGate = new();
    private readonly CancellationTokenRegistration cancellationRegistration;

    private Thread? thread;
    private Action? disposeRenderResources;
    private ExceptionDispatchInfo? failure;
    private int state = (int)ThreadingLifecycleState.Created;
    private int stopRequested;
    private int firstFrameReceived;
    private int firstFrameDispatched;
    private int firstFrameQueued;
    private long renderIteration;
    private long previousRenderFrameTimestamp;
    private long pendingPlatformRenderCallbackSequence;
    private long pendingResizeSequence;
    private long presentationDispatchSequence;
    private RenderPresentationChange? pendingPresentationChange;
    private long coalescedPresentationCount;
    private long supersededPresentationCount;
    private double configuredRenderHz;

    public RenderThreadRuntime(
        IEngineThreadingContext threading,
        EngineLifecycle lifecycle,
        ILogger logger,
        IEngineDiagnosticsSink? diagnostics = null)
    {
        this.threading = threading ?? throw new ArgumentNullException(nameof(threading));
        this.lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.diagnostics = diagnostics;

        messages = new BoundedMessageQueue<RenderMessage>(
            threading,
            ThreadRole.Platform,
            ThreadRole.Render,
            MessageCapacity);

        cancellationRegistration = threading.CancellationToken.Register(() =>
        {
            runtimeStarted.Set();
            wake.Set();
        });
    }

    public ThreadingLifecycleState State
        => (ThreadingLifecycleState)Volatile.Read(ref state);

    public bool IsStopped => stopped.IsSet;

    public void WaitForStopped() => stopped.Wait();

    public void Configure(Action disposeRenderResources)
        => this.disposeRenderResources = disposeRenderResources
            ?? throw new ArgumentNullException(nameof(disposeRenderResources));

    public void ConfigureRate(double hz)
    {
        configuredRenderHz = hz;
        tickScheduler.ConfigureRate(hz);
        logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render scheduler configured | RendererConfiguredHz={(hz > 0 ? hz.ToString("F3") : "unlimited")} ");
    }

    public void Start()
    {
        if (disposeRenderResources is null)
            throw new InvalidOperationException("Render resources must be configured before starting.");

        if (Interlocked.CompareExchange(
                ref state,
                (int)ThreadingLifecycleState.Starting,
                (int)ThreadingLifecycleState.Created)
            != (int)ThreadingLifecycleState.Created)
        {
            throw new InvalidOperationException($"Cannot start Render runtime in state {State}.");
        }

        thread = new Thread(Run)
        {
            IsBackground = false,
            Name = "TKE Render Thread"
        };
        logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render thread created | Name={thread.Name} | Id={thread.ManagedThreadId} | Role={ThreadRole.Render}");
        thread.Start();
        logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render waiting for initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        initialized.Wait();
        logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render finished waiting for initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        ThrowIfFailed();
    }

    public void StartRuntime()
    {
        threading.RequireRole(ThreadRole.Platform);
        logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render runtime start requested | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

        if (Interlocked.CompareExchange(
                ref state,
                (int)ThreadingLifecycleState.Running,
                (int)ThreadingLifecycleState.Starting)
            != (int)ThreadingLifecycleState.Starting)
        {
            ThrowIfFailed();
            throw new InvalidOperationException($"Cannot start Render runtime phase in state {State}.");
        }

        runtimeStarted.Set();
        logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render runtime start signal set | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Platform waiting for Render initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        renderInitialized.Wait();
        logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Platform finished waiting for Render initialization | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        ThrowIfFailed();
        logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render runtime started | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
    }

    public RenderMessageWriteResult PostFrame(long platformRenderCallbackSequence = 0, long resizeSequence = 0)
    {
        threading.RequireRole(ThreadRole.Platform);

        if (threading.CancellationToken.IsCancellationRequested ||
            State != ThreadingLifecycleState.Running)
            return RenderMessageWriteResult.Stopping;

        Volatile.Write(ref pendingPlatformRenderCallbackSequence, platformRenderCallbackSequence);
        Volatile.Write(ref pendingResizeSequence, resizeSequence);
        if (Interlocked.Exchange(ref firstFrameQueued, 1) == 0)
            logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                $"FIRST RENDER FRAME OBSERVED FROM PLATFORM | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

        return RenderMessageWriteResult.Accepted;
    }

    public RenderMessageWriteResult PostPresentationChange(RenderPresentationChange change)
    {
        threading.RequireRole(ThreadRole.Platform);

        if (threading.CancellationToken.IsCancellationRequested ||
            State != ThreadingLifecycleState.Running)
            return RenderMessageWriteResult.Stopping;

        lock (presentationGate)
        {
            if (pendingPresentationChange is RenderPresentationChange pending)
            {
                if (change.Generation <= pending.Generation)
                {
                    Interlocked.Increment(ref supersededPresentationCount);
                }
                else
                {
                    pendingPresentationChange = change;
                    Interlocked.Increment(ref coalescedPresentationCount);
                }
            }
            else
            {
                pendingPresentationChange = change;
            }
        }

        Volatile.Write(ref pendingResizeSequence, change.DiagnosticResizeCallbackSequence);

        logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"DIAGNOSTIC PRESENTATION STATE | MessageSequence={change.DiagnosticMessageSequence} | " +
            $"Generation={change.Generation} | Width={change.Extent.X} | Height={change.Extent.Y} | " +
            $"CoalescedPresentationCount={Volatile.Read(ref coalescedPresentationCount)} | " +
            $"SupersededPresentationCount={Volatile.Read(ref supersededPresentationCount)} | " +
            $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}");
        wake.Set();

        return RenderMessageWriteResult.Accepted;
    }

    public void StopAndJoin()
    {
        Thread? renderThread = thread;
        if (renderThread is null)
            return;

        if (ReferenceEquals(Thread.CurrentThread, renderThread))
            throw new InvalidOperationException("The Render thread cannot synchronously join itself.");

        threading.BeginShutdown();

        Interlocked.Exchange(ref stopRequested, 1);
        Interlocked.CompareExchange(
            ref state,
            (int)ThreadingLifecycleState.Stopping,
            (int)ThreadingLifecycleState.Running);

        messages.Complete();
        logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
            $"Render queue completed for shutdown | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        runtimeStarted.Set();
        wake.Set();
        logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"[SHUTDOWN TRACE] Render Join starting | State={State} | IsAlive={renderThread.IsAlive} | ThreadId={renderThread.ManagedThreadId}");
        renderThread.Join();
        logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"[SHUTDOWN TRACE] Render Join completed | State={State} | IsAlive={renderThread.IsAlive} | ThreadId={renderThread.ManagedThreadId}");

        if (!stopped.IsSet)
            throw new InvalidOperationException("The Render thread joined without reporting completion.");
    }

    public void ThrowIfFailed()
        => Volatile.Read(ref failure)?.Throw();

    public void Dispose()
    {
        StopAndJoin();
        cancellationRegistration.Dispose();
        initialized.Dispose();
        runtimeStarted.Dispose();
        renderInitialized.Dispose();
        stopped.Dispose();
        wake.Dispose();
        Volatile.Write(ref state, (int)ThreadingLifecycleState.Disposed);
    }

    private RenderMessageWriteResult TryWrite(RenderMessage message)
    {
        if (threading.CancellationToken.IsCancellationRequested ||
            State != ThreadingLifecycleState.Running)
            return RenderMessageWriteResult.Stopping;

        return messages.TryWrite(message)
            ? RenderMessageWriteResult.Accepted
            : RenderMessageWriteResult.Full;
    }

    private void Run()
    {
        bool renderResourcesInitialized = false;

        try
        {
            using (threading.EnterRole(ThreadRole.Render))
            {
                logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render thread entered Run | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                initialized.Set();
                logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render initialization wait started | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                WaitHandle.WaitAny([
                    runtimeStarted.WaitHandle,
                    threading.CancellationToken.WaitHandle
                ]);
                logger.Debug(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render initialization wait completed | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

                if (threading.CancellationToken.IsCancellationRequested ||
                    Volatile.Read(ref stopRequested) != 0)
                    return;

                logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render lifecycle initialization START | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                lifecycle.InitializeRenderAll();
                logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render lifecycle initialization COMPLETE | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                renderResourcesInitialized = true;
                renderInitialized.Set();
                logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"Render initialized signal set | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

                while (!threading.CancellationToken.IsCancellationRequested &&
                       Volatile.Read(ref stopRequested) == 0)
                {
                    if (!tickScheduler.WaitForNextTick(threading.CancellationToken, out double waitDurationMs))
                        break;

                    while (messages.TryRead(out RenderMessage message))
                    {
                        if (threading.CancellationToken.IsCancellationRequested ||
                            Volatile.Read(ref stopRequested) != 0)
                            break;

                        Dispatch(message);
                    }

                    DispatchLatestPresentationChange();

                    if (!threading.CancellationToken.IsCancellationRequested &&
                        Volatile.Read(ref stopRequested) == 0)
                    {
                        Dispatch(RenderMessage.ForFrame(), waitDurationMs);
                        tickScheduler.CompleteTick();
                    }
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
                nameof(RenderThreadRuntime),
                $"===== ENGINE THREAD FAILURE =====\nThread: Render\nManagedThreadId: {Environment.CurrentManagedThreadId}\nThreadRole: {ThreadRole.Render}\nState: {State}\nException: {exception}\nStackTrace: {exception.StackTrace}\n=================================",
                exception);

            try
            {
                threading.BeginShutdown();
            }
            catch (Exception cancellationFailure)
            {
                logger.Error(
                    LogCategory.Core,
                    nameof(RenderThreadRuntime),
                    "Render thread failed and cancellation signaling also failed.",
                    cancellationFailure);
            }

            // Render-owned resources must not be released while the Game thread
            // may still be leaving a frame that references them. The platform
            // shutdown coordinator stops Game first and then sets stopRequested
            // through StopAndJoin(), allowing this wait to complete without the
            // native window callback being blocked by the join.
            while (Volatile.Read(ref stopRequested) == 0)
                wake.WaitOne();

        }
        finally
        {
            logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                $"Render thread stopping | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Render}");
            if (renderResourcesInitialized)
            {
                try
                {
                    using (threading.EnterRole(ThreadRole.Render))
                        disposeRenderResources!();
                }
                catch (Exception exception)
                {
                    Interlocked.CompareExchange(
                        ref failure,
                        ExceptionDispatchInfo.Capture(exception),
                        null);

                    logger.Error(
                        LogCategory.Core,
                        nameof(RenderThreadRuntime),
                        $"Render resource disposal failed | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Render}",
                        exception);
                }
            }

            initialized.Set();
            renderInitialized.Set();
            wake.Set();
            Volatile.Write(ref state, (int)ThreadingLifecycleState.Stopped);
            stopped.Set();
            logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                $"Render thread stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Render}");
        }
    }

    private void Dispatch(RenderMessage message, double waitDurationMs = double.NaN)
    {
        switch (message.Kind)
        {
            case RenderMessageKind.Frame:
                long renderStart = Stopwatch.GetTimestamp();
                long iteration = Interlocked.Increment(ref renderIteration);
                double renderIntervalMs = previousRenderFrameTimestamp == 0
                    ? double.NaN
                    : Stopwatch.GetElapsedTime(previousRenderFrameTimestamp, renderStart).TotalMilliseconds;
                previousRenderFrameTimestamp = renderStart;
                if (Interlocked.Exchange(ref firstFrameReceived, 1) == 0)
                    logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                        $"FIRST RENDER FRAME RECEIVED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                lifecycle.Render();
                double executeDurationMs = Stopwatch.GetElapsedTime(renderStart).TotalMilliseconds;
                diagnostics?.PublishRenderSchedule(iteration, renderIntervalMs, waitDurationMs, executeDurationMs);
                logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                    $"DIAGNOSTIC RENDER OPPORTUNITY | Iteration={iteration} | RenderFrameId=assigned-by-renderer | " +
                    $"PlatformRenderCallbackSequence={Volatile.Read(ref pendingPlatformRenderCallbackSequence)} | " +
                    $"ResizeSequence={Volatile.Read(ref pendingResizeSequence)} | " +
                    $"IntervalMs={(double.IsNaN(renderIntervalMs) ? "n/a" : renderIntervalMs.ToString("F3"))} | " +
                     $"RenderTickIntervalMs={(double.IsNaN(renderIntervalMs) ? "n/a" : renderIntervalMs.ToString("F3"))} | " +
                     $"RenderWaitDurationMs={(double.IsNaN(waitDurationMs) ? "n/a" : waitDurationMs.ToString("F3"))} | " +
                     $"DurationMs={executeDurationMs:F3} | " +
                     $"RendererConfiguredHz={(configuredRenderHz > 0 ? configuredRenderHz.ToString("F3") : "unlimited")} | " +
                     $"ActualRenderHz={(double.IsNaN(renderIntervalMs) || renderIntervalMs <= 0 ? "n/a" : (1000d / renderIntervalMs).ToString("F3"))} | " +
                    $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}");
                if (Interlocked.Exchange(ref firstFrameDispatched, 1) == 0)
                    logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
                        $"FIRST RENDER FRAME DISPATCHED | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(message), message.Kind, "Unknown Render message.");
        }
    }

    private void DispatchLatestPresentationChange()
    {
        RenderPresentationChange? pending;
        lock (presentationGate)
        {
            pending = pendingPresentationChange;
            pendingPresentationChange = null;
        }

        if (pending is not RenderPresentationChange change ||
            change.Generation <= lastPresentationGeneration)
            return;

        long dispatchSequence = Interlocked.Increment(ref presentationDispatchSequence);
        logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"DIAGNOSTIC PRESENTATION DISPATCH | Timestamp={Stopwatch.GetTimestamp()} | DispatchSequence={dispatchSequence} | " +
            $"MessageSequence={change.DiagnosticMessageSequence} | ResizeCallbackSequence={change.DiagnosticResizeCallbackSequence} | " +
            $"Generation={change.Generation} | Width={change.Extent.X} | Height={change.Extent.Y} | " +
            $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}");

        lastPresentationGeneration = change.Generation;
        logger.Trace(LogCategory.Core, nameof(RenderThreadRuntime),
            $"DIAGNOSTIC PRESENTATION HANDLER | Timestamp={Stopwatch.GetTimestamp()} | HandlerSequence={dispatchSequence} | " +
            $"MessageSequence={change.DiagnosticMessageSequence} | Generation={change.Generation} | " +
            $"Width={change.Extent.X} | Height={change.Extent.Y} | " +
            $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}");
        presentationChanged?.Invoke(change);
    }

    private ulong lastPresentationGeneration;
    private Action<RenderPresentationChange>? presentationChanged;

    public void BindPresentationHandler(Action<RenderPresentationChange> handler)
        => presentationChanged = handler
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

}

internal enum RenderMessageWriteResult
{
    Accepted,
    Full,
    Stopping
}
