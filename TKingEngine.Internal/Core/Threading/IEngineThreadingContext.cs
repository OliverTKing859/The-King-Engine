namespace TKingEngine.Internal.Core.Threading;

/// <summary>
///     Internal contract for engine-owned execution-role scopes, affinity checks,
///     and the engine-lifetime cancellation token.
/// </summary>
internal interface IEngineThreadingContext : IDisposable
{
    ThreadingLifecycleState State { get; }

    CancellationToken CancellationToken { get; }

    ThreadRole CurrentRole { get; }

    int CurrentManagedThreadId { get; }

    bool IsRoleOwnerThread(ThreadRole role);

    void Start();

    IDisposable EnterRole(ThreadRole role);

    void RequireRole(ThreadRole expectedRole);

    void RequireRoleOwnerThread(ThreadRole expectedRole);

    void ReleaseRoleOwner(ThreadRole role);

    void BeginShutdown();

    void CompleteShutdown();

    void AcknowledgeRuntimeStopped();
}
