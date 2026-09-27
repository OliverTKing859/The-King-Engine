namespace TKingEngine.Core.Threading;

/// <summary>Controls cancellation for one accepted Worker request.</summary>
internal sealed class WorkerJob : IDisposable
{
    private readonly CancellationTokenSource cancellation;

    internal WorkerJob(ulong id, ulong generation, CancellationTokenSource cancellation)
    {
        Id = id;
        Generation = generation;
        this.cancellation = cancellation;
    }

    public ulong Id { get; }

    public ulong Generation { get; }

    public CancellationToken Token => cancellation.Token;

    public void Cancel() => cancellation.Cancel();

    public void Dispose() => cancellation.Dispose();
}
