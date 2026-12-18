namespace TKingEngine.Internal.Core.Threading;

using TKingEngine.Internal.Composition;

/// <summary>
///     Internal contract for engine-owned execution-role scopes, affinity checks,
///     and the engine-lifetime cancellation token.
/// </summary>
[ModuleServiceContract("Engine", "Window", "Input", "Cursor", "Graphics", "Time", "Mesh", "Texture", "Material", "Camera", "Renderer", "Shader", "UserInterface", "Configuration")]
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
