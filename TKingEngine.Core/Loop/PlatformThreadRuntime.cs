using System.Runtime.ExceptionServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Loop;

/// <summary>Owns the physical Platform execution context for native callbacks and commands.</summary>
internal sealed class PlatformThreadRuntime : IDisposable
{
    private readonly IEngineThreadingContext threading;
    private readonly ILogger logger;
    private Thread? thread;
    private ExceptionDispatchInfo? failure;
    private int state = (int)ThreadingLifecycleState.Created;

    public PlatformThreadRuntime(IEngineThreadingContext threading, ILogger logger)
    {
        this.threading = threading ?? throw new ArgumentNullException(nameof(threading));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public ThreadingLifecycleState State
        => (ThreadingLifecycleState)Volatile.Read(ref state);

    public void Run(Action execute)
    {
        ArgumentNullException.ThrowIfNull(execute);

        if (Interlocked.CompareExchange(
                ref state,
                (int)ThreadingLifecycleState.Starting,
                (int)ThreadingLifecycleState.Created)
            != (int)ThreadingLifecycleState.Created)
        {
            throw new InvalidOperationException($"Cannot start Platform runtime in state {State}.");
        }

        thread = new Thread(() => Execute(execute))
        {
            IsBackground = false,
            Name = "TKE Platform Thread"
        };
        thread.Start();
        thread.Join();

        Volatile.Read(ref failure)?.Throw();
    }

    public void Dispose()
    {
        Thread? platformThread = thread;
        if (platformThread is not null && !ReferenceEquals(platformThread, Thread.CurrentThread))
            platformThread.Join();

        Volatile.Write(ref state, (int)ThreadingLifecycleState.Disposed);
    }

    private void Execute(Action execute)
    {
        try
        {
            Volatile.Write(ref state, (int)ThreadingLifecycleState.Running);
            using (threading.EnterRole(ThreadRole.Platform))
                execute();
        }
        catch (Exception exception)
        {
            Interlocked.CompareExchange(
                ref failure,
                ExceptionDispatchInfo.Capture(exception),
                null);

            logger.Error(
                LogCategory.Core,
                nameof(PlatformThreadRuntime),
                "Platform thread failed.",
                exception);

            try
            {
                threading.BeginShutdown();
            }
            catch (Exception cancellationFailure)
            {
                logger.Error(
                    LogCategory.Core,
                    nameof(PlatformThreadRuntime),
                    "Platform thread failed and cancellation signaling also failed.",
                    cancellationFailure);
            }
        }
        finally
        {
            Volatile.Write(ref state, (int)ThreadingLifecycleState.Stopped);
        }
    }
}
