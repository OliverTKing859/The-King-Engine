using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Threading;

/// <summary>Bounded engine-owned pool for isolated CPU/I/O work and owner-delivered results.</summary>
internal sealed class WorkerPool : IDisposable
{
    private const int WorkCapacity = 256;

    private readonly IEngineThreadingContext threading;
    private readonly ILogger logger;
    private readonly BoundedMessageQueue<WorkItem> work;
    private readonly BoundedMessageQueue<WorkerResult> results;
    private readonly AutoResetEvent[] workerWakes;
    private readonly CountdownEvent workersStopped;
    private readonly CancellationTokenRegistration cancellationRegistration;
    private readonly ConcurrentDictionary<ulong, WorkerJob> jobs = new();
    private readonly Thread[] workers;
    private int state = (int)ThreadingLifecycleState.Created;
    private long nextJobId;
    private ExceptionDispatchInfo? failure;

    public WorkerPool(
        IEngineThreadingContext threading,
        ILogger logger,
        int workerCount,
        int resultCapacity = WorkCapacity)
    {
        this.threading = threading ?? throw new ArgumentNullException(nameof(threading));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

        if (workerCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(workerCount));
        if (resultCapacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(resultCapacity));

        work = new BoundedMessageQueue<WorkItem>(
            threading,
            ThreadRole.Game,
            ThreadRole.Worker,
            WorkCapacity);
        results = new BoundedMessageQueue<WorkerResult>(
            threading,
            ThreadRole.Worker,
            ThreadRole.Game,
            resultCapacity);

        workers = new Thread[workerCount];
        workerWakes = Enumerable.Range(0, workerCount)
            .Select(_ => new AutoResetEvent(false))
            .ToArray();
        workersStopped = new CountdownEvent(workerCount);
        cancellationRegistration = threading.CancellationToken.Register(SignalWorkerWakes);
    }

    public static int DefaultWorkerCount
        => Math.Max(1, Environment.ProcessorCount - 2);

    public ThreadingLifecycleState State
        => (ThreadingLifecycleState)Volatile.Read(ref state);

    public bool AreWorkersStopped => workersStopped.IsSet;

    public void WaitForWorkersStopped() => workersStopped.Wait();

    public void Start()
    {
        threading.RequireRole(ThreadRole.Platform);

        if (Interlocked.CompareExchange(
                ref state,
                (int)ThreadingLifecycleState.Starting,
                (int)ThreadingLifecycleState.Created)
            != (int)ThreadingLifecycleState.Created)
        {
            throw new InvalidOperationException($"Cannot start Worker pool in state {State}.");
        }

        for (int i = 0; i < workers.Length; i++)
        {
            int workerIndex = i;
            workers[i] = new Thread(() => RunWorker(workerIndex))
            {
                IsBackground = false,
                Name = $"TKE Worker {workerIndex + 1:00}"
            };
            logger.Info(LogCategory.Core, nameof(WorkerPool),
                $"Worker {workerIndex + 1:00} created | Name={workers[i].Name} | Id={workers[i].ManagedThreadId} | Role={ThreadRole.Worker}");
            workers[i].Start();
        }

        Volatile.Write(ref state, (int)ThreadingLifecycleState.Running);
    }

    public WorkerJob? Submit<T>(
        Func<CancellationToken, T> work,
        ulong generation = 0,
        CancellationToken cancellationToken = default)
    {
        threading.RequireRole(ThreadRole.Game);
        ArgumentNullException.ThrowIfNull(work);

        if (State != ThreadingLifecycleState.Running ||
            threading.CancellationToken.IsCancellationRequested)
            return null;

        CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            threading.CancellationToken,
            cancellationToken);
        var job = new WorkerJob(
            unchecked((ulong)Interlocked.Increment(ref nextJobId)),
            generation,
            cancellation);

        jobs[job.Id] = job;
        if (!this.work.TryWrite(new WorkItem(
                job,
                token => work(token))) )
        {
            jobs.TryRemove(job.Id, out _);
            job.Cancel();
            job.Dispose();
            return null;
        }

        SignalWorkerWakes();
        logger.Debug(LogCategory.Core, nameof(WorkerPool),
            $"WorkerPool shutdown wake signaled | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
        return job;
    }

    public bool TryReadResult(out WorkerResult result)
    {
        threading.RequireRole(ThreadRole.Game);
        return results.TryRead(out result);
    }

    public void StopAndJoin()
    {
        ThreadingLifecycleState current = State;
        if (current is ThreadingLifecycleState.Created or ThreadingLifecycleState.Stopped or ThreadingLifecycleState.Disposed)
            return;

        threading.RequireRole(ThreadRole.Platform);

        threading.BeginShutdown();

        Volatile.Write(ref state, (int)ThreadingLifecycleState.Stopping);
        work.Complete();

        foreach (WorkerJob job in jobs.Values)
            job.Cancel();

        SignalWorkerWakes();
        logger.Info(LogCategory.Core, nameof(WorkerPool),
            $"[SHUTDOWN TRACE] Worker joins starting | State={State} | Workers={workers.Length}");
        for (int i = 0; i < workers.Length; i++)
        {
            if (workers[i] is { } worker)
            {
                logger.Info(LogCategory.Core, nameof(WorkerPool),
                    $"[SHUTDOWN TRACE] Worker Join starting | Index={i} | IsAlive={worker.IsAlive} | ThreadId={worker.ManagedThreadId}");
                worker.Join();
                logger.Info(LogCategory.Core, nameof(WorkerPool),
                    $"[SHUTDOWN TRACE] Worker Join completed | Index={i} | IsAlive={worker.IsAlive} | ThreadId={worker.ManagedThreadId}");
            }
        }

        workersStopped.Wait();
        logger.Info(LogCategory.Core, nameof(WorkerPool),
            $"[SHUTDOWN TRACE] WorkersStopped | State={State} | IsSet={workersStopped.IsSet}");
        Volatile.Write(ref state, (int)ThreadingLifecycleState.Stopped);
    }

    public void ThrowIfFailed()
        => Volatile.Read(ref failure)?.Throw();

    public void Dispose()
    {
        if (State is not ThreadingLifecycleState.Disposed)
            StopAndJoin();

        foreach (WorkerJob job in jobs.Values)
        {
            if (jobs.TryRemove(job.Id, out _))
                job.Dispose();
        }

        cancellationRegistration.Dispose();
        workersStopped.Dispose();
        foreach (AutoResetEvent workerWake in workerWakes)
            workerWake.Dispose();
        Volatile.Write(ref state, (int)ThreadingLifecycleState.Disposed);
    }

    private void RunWorker(int workerIndex)
    {
        try
        {
            using (threading.EnterRole(ThreadRole.Worker))
            {
                logger.Info(LogCategory.Core, nameof(WorkerPool),
                    $"Worker {workerIndex + 1:00} started | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
                while (!threading.CancellationToken.IsCancellationRequested &&
                       State != ThreadingLifecycleState.Stopping)
                {
                    workerWakes[workerIndex].WaitOne();

                    while (work.TryRead(out WorkItem? item))
                    {
                        if (item is null)
                            continue;

                        Execute(item);

                        if (threading.CancellationToken.IsCancellationRequested)
                            break;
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
                nameof(WorkerPool),
                $"WORKER FAILURE\nWorker: {workerIndex + 1:00}\nThreadId: {Environment.CurrentManagedThreadId}\nThreadRole: {ThreadRole.Worker}\nException: {exception}\nStackTrace: {exception.StackTrace}",
                exception);
        }
        finally
        {
            workersStopped.Signal();
            logger.Info(LogCategory.Core, nameof(WorkerPool),
                $"Worker {workerIndex + 1:00} stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Worker}");
        }
    }

    private void Execute(WorkItem item)
    {
        WorkerResult result;
        try
        {
            if (item.Job.Token.IsCancellationRequested)
            {
                result = new WorkerResult(
                    item.Job.Id,
                    item.Job.Generation,
                    WorkerWorkStatus.Cancelled,
                    null,
                    null);
            }
            else
            {
                result = new WorkerResult(
                    item.Job.Id,
                    item.Job.Generation,
                    WorkerWorkStatus.Completed,
                    item.Execute(item.Job.Token),
                    null);
            }
        }
        catch (OperationCanceledException) when (item.Job.Token.IsCancellationRequested)
        {
            result = new WorkerResult(
                item.Job.Id,
                item.Job.Generation,
                WorkerWorkStatus.Cancelled,
                null,
                null);
        }
        catch (Exception exception)
        {
            result = new WorkerResult(
                item.Job.Id,
                item.Job.Generation,
                WorkerWorkStatus.Failed,
                null,
                exception);
        }

        jobs.TryRemove(item.Job.Id, out _);
        if (!results.TryWrite(result))
        {
            item.Job.Dispose();
            return;
        }

        item.Job.Dispose();
    }

    private void SignalWorkerWakes()
    {
        foreach (AutoResetEvent workerWake in workerWakes)
            workerWake.Set();
    }

    private sealed class WorkItem
    {
        private readonly Func<CancellationToken, object?> execute;

        public WorkItem(WorkerJob job, Func<CancellationToken, object?> execute)
        {
            Job = job ?? throw new ArgumentNullException(nameof(job));
            this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
        }

        public WorkerJob Job { get; }

        public object? Execute(CancellationToken token) => execute(token);
    }
}
