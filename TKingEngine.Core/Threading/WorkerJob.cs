using TKingEngine.Composition.Modules.Contracts;

namespace TKingEngine.Core.Threading;

/// <summary>Controls cancellation for one accepted Worker request.</summary>
internal sealed class WorkerJob : IDisposable, IEngineWorkerJob
{
    private readonly CancellationTokenSource _cancellation;
    private readonly ManualResetEventSlim _completed = new(false);

    internal WorkerJob(ulong id, ulong generation, CancellationTokenSource cancellation)
    {
        Id = id;
        Generation = generation;
        this._cancellation = cancellation;
    }

    public ulong Id { get; }

    public ulong Generation { get; }

    public CancellationToken Token => _cancellation.Token;

    internal Action<WorkerResult>? Completed { get; set; }

    public void Cancel() => _cancellation.Cancel();

    public void Dispose() => _cancellation.Dispose();

    internal void MarkCompleted() => _completed.Set();
    internal void WaitForCompletion() => _completed.Wait();
    void IEngineWorkerJob.WaitForCompletion() => WaitForCompletion();
    internal void DisposeCompletionSignal() => _completed.Dispose();
}
