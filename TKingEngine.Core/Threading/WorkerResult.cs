using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Threading;

/// <summary>Immutable result transferred from a Worker to its declared owner.</summary>
internal readonly record struct WorkerResult(
    ulong            JobId,
    ulong            Generation,
    WorkerWorkStatus Status,
    object?          Value,
    Exception?       Error
    ) : IEngineWorkerResult
{
    public bool IsCompleted => Status == WorkerWorkStatus.Completed;
    public bool IsFailed => Status == WorkerWorkStatus.Failed;
}
