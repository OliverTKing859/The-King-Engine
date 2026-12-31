using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Threading;

/// <summary>Bounded engine-owned pool for isolated CPU/I/O work and owner-delivered results.</summary>
internal sealed class WorkerPool : IDisposable, IEngineWorkerPool
{
    private const int WorkCapacity = 256;

    private readonly IEngineThreadingContext                _threading;
    private readonly ILogger                                _logger;
    private readonly BoundedMessageQueue<WorkItem>          _work;
    private readonly BoundedMessageQueue<WorkerResult>      _results;
    private readonly AutoResetEvent[]                       _workerWakes;
    private readonly CountdownEvent                         _workersStopped;
    private readonly CancellationTokenRegistration          _cancellationRegistration;
    private readonly ConcurrentDictionary<ulong, WorkerJob> _jobs = new();
    private readonly ConcurrentQueue<WorkerResult>          _overflowResults = new();
    private readonly Thread[]                               _workers;
    private          int                                    _state = (int)ThreadingLifecycleState.Created;
    private          long                                   _nextJobId;
    private          ExceptionDispatchInfo?                 _failure;

    public static int DefaultWorkerCount
        => Math.Max(1, Environment.ProcessorCount - 2);

    public ThreadingLifecycleState State
        => (ThreadingLifecycleState)Volatile.Read(ref _state);

    public bool AreWorkersStopped => _workersStopped.IsSet;

    public WorkerPool(
        IEngineThreadingContext threading,
        ILogger                 logger,
        int                     workerCount,
        int                     resultCapacity = WorkCapacity
        )
    {
        this._threading = threading ?? throw new ArgumentNullException(nameof(threading));
        this._logger    = logger    ?? throw new ArgumentNullException(nameof(logger));

        if (workerCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(workerCount));

        if (resultCapacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(resultCapacity));

        _work    = new BoundedMessageQueue<WorkItem>(
            threading,
            ThreadRole.Game,
            ThreadRole.Worker,
            WorkCapacity
            );
        _results = new BoundedMessageQueue<WorkerResult>(
            threading,
            ThreadRole.Worker,
            ThreadRole.Game,
            resultCapacity
            );

        _workers                  = new Thread[workerCount];
        _workerWakes              = Enumerable.Range(0, workerCount)
            .Select(_ => new AutoResetEvent(false))
            .ToArray();
        _workersStopped           = new CountdownEvent(workerCount);
        _cancellationRegistration = threading.CancellationToken.Register(SignalWorkerWakes);
    }

    public void WaitForWorkersStopped() => _workersStopped.Wait();

    public void Start()
    {
        _threading.RequireRole(ThreadRole.Platform);

        if (Interlocked.CompareExchange(
                ref _state,
                (int)ThreadingLifecycleState.Starting,
                (int)ThreadingLifecycleState.Created
                )
            != (int)ThreadingLifecycleState.Created)
        {
            throw new InvalidOperationException(
                $"Cannot start Worker pool in state {State}."
                );
        }

        for (int i = 0; i < _workers.Length; i++)
        {
            int workerIndex = i;
            _workers[i] = new Thread(() => RunWorker(workerIndex))
            {
                IsBackground = false,
                Name = $"TKE Worker {workerIndex + 1:00}"
            };
            _logger.Info(LogCategory.Core, nameof(WorkerPool),
                $"Worker {workerIndex + 1:00} created | Name={_workers[i].Name} | Id={_workers[i].ManagedThreadId} | Role={ThreadRole.Worker}"
            );
            _workers[i].Start();
        }

        Volatile.Write(ref _state, (int)ThreadingLifecycleState.Running);
    }

    public WorkerJob? Submit<T>(
        Func<CancellationToken, T> work,
        ulong                      generation = 0,
        CancellationToken          cancellationToken = default,
        Action<WorkerResult>?      completed = null
        )
    {
        _threading.RequireRole(ThreadRole.Game);
        ArgumentNullException.ThrowIfNull(work);

        if (State != ThreadingLifecycleState.Running ||
            _threading.CancellationToken.IsCancellationRequested)
            return null;

        CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            _threading.CancellationToken,
            cancellationToken
            );
        var job = new WorkerJob(
            unchecked((ulong)Interlocked.Increment(ref _nextJobId)),
            generation,
            cancellation
            );
        job.Completed = completed;

        _jobs[job.Id] = job;
        if (!this._work.TryWrite(new WorkItem(
                job,
                token => work(token)
                )
        ) )
        {
            _jobs.TryRemove(job.Id, out _);
            job.Cancel();
            job.Dispose();

            return null;
        }

        SignalWorkerWakes();
        _logger.Debug(LogCategory.Core, nameof(WorkerPool),
            $"WorkerPool shutdown wake signaled | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
        );

        return job;
    }

    public bool TryReadResult(out WorkerResult result)
    {
        _threading.RequireRole(ThreadRole.Game);

        return _results.TryRead(out result);
    }

    public void StopAndJoin()
    {
        ThreadingLifecycleState current = State;
        if (current is ThreadingLifecycleState.Created or ThreadingLifecycleState.Stopped or ThreadingLifecycleState.Disposed)
            return;

        _threading.RequireRole(ThreadRole.Platform);

        _threading.BeginShutdown();

        Volatile.Write(ref _state, (int)ThreadingLifecycleState.Stopping);
        _work.Complete();

        foreach (WorkerJob job in _jobs.Values)
            job.Cancel();

        SignalWorkerWakes();
        _logger.Info(LogCategory.Core, nameof(WorkerPool),
            $"[SHUTDOWN TRACE] Worker joins starting | State={State} | Workers={_workers.Length}"
        );
        for (int i = 0; i < _workers.Length; i++)
        {
            if (_workers[i] is { } worker)
            {
                _logger.Info(LogCategory.Core, nameof(WorkerPool),
                    $"[SHUTDOWN TRACE] Worker Join starting | Index={i} | IsAlive={worker.IsAlive} | ThreadId={worker.ManagedThreadId}"
                );
                worker.Join();
                _logger.Info(LogCategory.Core, nameof(WorkerPool),
                    $"[SHUTDOWN TRACE] Worker Join completed | Index={i} | IsAlive={worker.IsAlive} | ThreadId={worker.ManagedThreadId}"
                );
            }
        }

        _workersStopped.Wait();
        _logger.Info(LogCategory.Core, nameof(WorkerPool),
            $"[SHUTDOWN TRACE] WorkersStopped | State={State} | IsSet={_workersStopped.IsSet}"
        );
        Volatile.Write(ref _state, (int)ThreadingLifecycleState.Stopped);
    }

    public void ThrowIfFailed()
        => Volatile.Read(ref _failure)?.Throw();

    public void Dispose()
    {
        if (State is not ThreadingLifecycleState.Disposed)
            StopAndJoin();

        foreach (WorkerJob job in _jobs.Values)
        {
            if (_jobs.TryRemove(job.Id, out _))
            {
                job.Dispose();
                job.DisposeCompletionSignal();
            }
        }

        _cancellationRegistration.Dispose();
        _workersStopped.Dispose();
        foreach (AutoResetEvent workerWake in _workerWakes)
            workerWake.Dispose();
        Volatile.Write(ref _state, (int)ThreadingLifecycleState.Disposed);
    }

    /// <summary>Delivers completed worker results on the owning Game thread.</summary>
    public void DispatchResults()
    {
        _threading.RequireRole(ThreadRole.Game);
        while (_results.TryRead(out WorkerResult result) || _overflowResults.TryDequeue(out result))
        {
            if (_jobs.TryRemove(result.JobId, out WorkerJob? job))
            {
                try
                {
                    job.Completed?.Invoke(result);
                }

                catch (Exception exception)
                {
                    _logger.Error(LogCategory.Core, nameof(WorkerPool),
                        $"Worker completion callback failed for job {result.JobId}.", exception
                    );
                }

                finally
                {
                    job.Dispose();
                    job.DisposeCompletionSignal();
                }
            }
        }
    }

    IEngineWorkerJob? IEngineWorkerPool.Submit<T>(
        Func<CancellationToken, T>   work,
        ulong                        generation,
        CancellationToken            cancellationToken,
        Action<IEngineWorkerResult>? completed
        )
        => Submit(
            work,
            generation,
            cancellationToken,
            completed is null ? null : result => completed(result)
            );

    bool IEngineWorkerPool.TryReadResult(out IEngineWorkerResult result)
    {
        if (TryReadResult(out WorkerResult workerResult))
        {
            result = workerResult;

            return true;
        }

        result = null!;

        return false;
    }

    private void RunWorker(int workerIndex)
    {
        try
        {
            using (_threading.EnterRole(ThreadRole.Worker))
            {
                _logger.Info(LogCategory.Core, nameof(WorkerPool),
                    $"Worker {workerIndex + 1:00} started | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
                );
                while (!_threading.CancellationToken.IsCancellationRequested &&
                       State != ThreadingLifecycleState.Stopping)
                {
                    _workerWakes[workerIndex].WaitOne();

                    while (_work.TryRead(out WorkItem? item))
                    {
                        if (item is null)
                            continue;

                        Execute(item);

                        if (_threading.CancellationToken.IsCancellationRequested)
                            break;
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
                nameof(WorkerPool),
                $"WORKER FAILURE\nWorker: {workerIndex + 1:00}\nThreadId: {Environment.CurrentManagedThreadId}\nThreadRole: {ThreadRole.Worker}\nException: {exception}\nStackTrace: {exception.StackTrace}",
                exception
                );
        }

        finally
        {
            _workersStopped.Signal();
            _logger.Info(LogCategory.Core, nameof(WorkerPool),
                $"Worker {workerIndex + 1:00} stopped | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={ThreadRole.Worker}"
            );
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
                    null
                    );
            }

            else
            {
                result = new WorkerResult(
                    item.Job.Id,
                    item.Job.Generation,
                    WorkerWorkStatus.Completed,
                    item.Execute(item.Job.Token),
                    null
                    );
            }
        }

        catch (OperationCanceledException) when (item.Job.Token.IsCancellationRequested)
        {
            result = new WorkerResult(
                item.Job.Id,
                item.Job.Generation,
                WorkerWorkStatus.Cancelled,
                null,
                null
                );
        }

        catch (Exception exception)
        {
            result = new WorkerResult(
                item.Job.Id,
                item.Job.Generation,
                WorkerWorkStatus.Failed,
                null,
                exception
                );
        }

        if (!_results.TryWrite(result))
        {
            _overflowResults.Enqueue(result);
            item.Job.MarkCompleted();

            return;
        }

        item.Job.MarkCompleted();
    }

    private void SignalWorkerWakes()
    {
        foreach (AutoResetEvent workerWake in _workerWakes)
            workerWake.Set();
    }
}
