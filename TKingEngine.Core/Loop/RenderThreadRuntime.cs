using System.Runtime.ExceptionServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Threading;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Loop;

/// <summary>Owns the physical Render execution context and all Render-owned lifecycle work.</summary>
internal sealed class RenderThreadRuntime : IDisposable
{
    private const int MessageCapacity = 256;

    private readonly IEngineThreadingContext threading;
    private readonly EngineLifecycle lifecycle;
    private readonly ILogger logger;
    private readonly BoundedMessageQueue<RenderMessage> messages;
    private readonly ManualResetEventSlim initialized = new(false);
    private readonly ManualResetEventSlim runtimeStarted = new(false);
    private readonly ManualResetEventSlim renderInitialized = new(false);
    private readonly AutoResetEvent wake = new(false);
    private readonly CancellationTokenRegistration cancellationRegistration;

    private Thread? thread;
    private Action? disposeRenderResources;
    private ExceptionDispatchInfo? failure;
    private int state = (int)ThreadingLifecycleState.Created;
    private int stopRequested;

    public RenderThreadRuntime(
        IEngineThreadingContext threading,
        EngineLifecycle lifecycle,
        ILogger logger)
    {
        this.threading = threading ?? throw new ArgumentNullException(nameof(threading));
        this.lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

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

    public void Configure(Action disposeRenderResources)
        => this.disposeRenderResources = disposeRenderResources
            ?? throw new ArgumentNullException(nameof(disposeRenderResources));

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
        thread.Start();
        initialized.Wait();
        ThrowIfFailed();
    }

    public void StartRuntime()
    {
        threading.RequireRole(ThreadRole.Platform);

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
        renderInitialized.Wait();
        ThrowIfFailed();
    }

    public bool PostFrame(FrameContextSnapshot snapshot)
    {
        threading.RequireRole(ThreadRole.Platform);
        ArgumentNullException.ThrowIfNull(snapshot);

        bool queued = TryWrite(RenderMessage.ForFrame(snapshot));
        if (queued)
            wake.Set();

        return queued;
    }

    public bool PostPresentationChange(RenderPresentationChange change)
    {
        threading.RequireRole(ThreadRole.Platform);

        bool queued = TryWrite(RenderMessage.ForPresentation(change));
        if (queued)
            wake.Set();

        return queued;
    }

    public void StopAndJoin()
    {
        Thread? renderThread = thread;
        if (renderThread is null)
            return;

        if (ReferenceEquals(Thread.CurrentThread, renderThread))
            throw new InvalidOperationException("The Render thread cannot synchronously join itself.");

        Interlocked.Exchange(ref stopRequested, 1);
        Interlocked.CompareExchange(
            ref state,
            (int)ThreadingLifecycleState.Stopping,
            (int)ThreadingLifecycleState.Running);

        messages.Complete();
        runtimeStarted.Set();
        wake.Set();
        renderThread.Join();

        if (State != ThreadingLifecycleState.Disposed)
            Volatile.Write(ref state, (int)ThreadingLifecycleState.Stopped);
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
        wake.Dispose();
        Volatile.Write(ref state, (int)ThreadingLifecycleState.Disposed);
    }

    private bool TryWrite(RenderMessage message)
        => !threading.CancellationToken.IsCancellationRequested
            && State == ThreadingLifecycleState.Running
            && messages.TryWrite(message);

    private void Run()
    {
        bool renderResourcesInitialized = false;

        try
        {
            using (threading.EnterRole(ThreadRole.Render))
            {
                initialized.Set();
                WaitHandle.WaitAny([
                    runtimeStarted.WaitHandle,
                    threading.CancellationToken.WaitHandle
                ]);

                if (threading.CancellationToken.IsCancellationRequested ||
                    Volatile.Read(ref stopRequested) != 0)
                    return;

                lifecycle.InitializeRenderAll();
                renderResourcesInitialized = true;
                renderInitialized.Set();

                while (!threading.CancellationToken.IsCancellationRequested &&
                       Volatile.Read(ref stopRequested) == 0)
                {
                    wake.WaitOne();

                    while (messages.TryRead(out RenderMessage message))
                    {
                        if (threading.CancellationToken.IsCancellationRequested ||
                            Volatile.Read(ref stopRequested) != 0)
                            break;

                        Dispatch(message);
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
                "Render thread failed.",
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
        }
        finally
        {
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
                }
            }

            initialized.Set();
            renderInitialized.Set();
            Volatile.Write(ref state, (int)ThreadingLifecycleState.Stopped);
            wake.Set();
        }
    }

    private void Dispatch(RenderMessage message)
    {
        switch (message.Kind)
        {
            case RenderMessageKind.Frame:
                if (message.Frame is not null)
                    lifecycle.Render(message.Frame.CreateRenderContext());
                break;

            case RenderMessageKind.Presentation:
                if (message.Presentation.Generation > lastPresentationGeneration)
                {
                    lastPresentationGeneration = message.Presentation.Generation;
                    presentationChanged?.Invoke(message.Presentation);
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(message), message.Kind, "Unknown Render message.");
        }
    }

    private ulong lastPresentationGeneration;
    private Action<RenderPresentationChange>? presentationChanged;

    public void BindPresentationHandler(Action<RenderPresentationChange> handler)
        => presentationChanged = handler
            ?? throw new ArgumentNullException(nameof(handler));

    private enum RenderMessageKind
    {
        Frame,
        Presentation
    }

    private readonly record struct RenderMessage(
        RenderMessageKind Kind,
        FrameContextSnapshot? Frame,
        RenderPresentationChange Presentation)
    {
        public static RenderMessage ForFrame(FrameContextSnapshot frame)
            => new(RenderMessageKind.Frame, frame, default);

        public static RenderMessage ForPresentation(RenderPresentationChange presentation)
            => new(RenderMessageKind.Presentation, null, presentation);
    }
}
