namespace TKingEngine.Core.Threading;

/// <summary>
///     Queued unit of work pairing a job with its execute delegate.
/// </summary>
internal sealed class WorkItem
{
    private readonly Func<CancellationToken, object?> _execute;

    public WorkerJob Job { get; }

    public WorkItem(WorkerJob job, Func<CancellationToken, object?> execute)
    {
        Job           = job     ?? throw new ArgumentNullException(nameof(job));
        this._execute = execute ?? throw new ArgumentNullException(nameof(execute));
    }

    public object? Execute(CancellationToken token) => _execute(token);
}