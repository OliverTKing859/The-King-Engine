using TKingEngine.API.Core.Game;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Internal.Core.Threading;

internal interface IEngineWorkerJob
{
    ulong Id { get; }
    ulong Generation { get; }
    void Cancel();
    void WaitForCompletion();
}

internal interface IEngineWorkerResult
{
    bool IsCompleted { get; }
    bool IsFailed { get; }
    object? Value { get; }
    Exception? Error { get; }
}

[ModuleServiceContract("Engine", "Shader", "Configuration")]
internal interface IEngineWorkerPool
{
    IEngineWorkerJob? Submit<T>(
        Func<CancellationToken, T> work,
        ulong generation = 0,
        CancellationToken cancellationToken = default,
        Action<IEngineWorkerResult>? completed = null);

    bool TryReadResult(out IEngineWorkerResult result);
}

[ModuleServiceContract("Engine", "Shader")]
internal interface IEngineGameThreadServices
{
    bool PostAction(Action action);
    bool PostWindowConfiguration(WindowSettingsChange change);
    bool PostInputEvent(PlatformInputEvent inputEvent);
    void Wake();
}
