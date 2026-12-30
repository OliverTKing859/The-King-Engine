namespace TKingEngine.Composition.Runtime;

/// <summary>
///     Rollback and Cleanup responsibility: rolls back a failed composition and aggregates
///     cleanup failures without masking the original build failure. The original
///     <c>AggregateException</c> semantics are preserved.
/// </summary>
internal static class CompositionCleanup
{
    public static void Rollback(EngineRuntimeCore runtime, Exception buildFailure)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(buildFailure);

        var cleanupFailures = new List<Exception>();
        try
        {
            runtime.Orchestrator.RollbackComposition();
        }

        catch (Exception exception)
        {
            cleanupFailures.Add(exception);
        }

        try
        {
            runtime.WorkerPool.Dispose();
        }

        catch (Exception exception)
        {
            cleanupFailures.Add(exception);
        }

        try
        {
            runtime.Threading.Dispose();
        }

        catch (Exception exception)
        {
            cleanupFailures.Add(exception);
        }

        if (cleanupFailures.Count == 0)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(buildFailure).Throw();

        cleanupFailures.Insert(0, buildFailure);
        throw new AggregateException(
            "Engine composition failed and rollback cleanup reported errors.",
            cleanupFailures
            );
    }
}