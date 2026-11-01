namespace TKingEngine.Core.Threading;

/// <summary>Controls cancellation for one accepted Worker request.</summary>
internal sealed class WorkerJob : IDisposable
{
    private readonly CancellationTokenSource _cancellation;

    internal WorkerJob(ulong id, ulong generation, CancellationTokenSource cancellation)
    {
        Id = id;
        Generation = generation;
        this._cancellation = cancellation;
    }

    public ulong Id { get; }

    public ulong Generation { get; }

    public CancellationToken Token => _cancellation.Token;

    public void Cancel() => _cancellation.Cancel();

    public void Dispose() => _cancellation.Dispose();
}
