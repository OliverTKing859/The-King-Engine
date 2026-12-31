using TKingEngine.API.Core.Game;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Internal.Core.Threading;

public interface IEngineWorkerJob
{
    ulong Id { get; }
    ulong Generation { get; }
    void Cancel();
    void WaitForCompletion();
}

public interface IEngineWorkerResult
{
    bool IsCompleted { get; }
    bool IsFailed { get; }
    object? Value { get; }
    Exception? Error { get; }
}

[ModuleContractPolicy("Engine", "Shader", "Configuration")]
public interface IEngineWorkerPool : IDisposable
{
    IEngineWorkerJob? Submit<T>(
        Func<CancellationToken, T>   work,
        ulong                        generation = 0,
        CancellationToken            cancellationToken = default,
        Action<IEngineWorkerResult>? completed = null
        );

    bool TryReadResult(out IEngineWorkerResult result);
}

[ModuleContractPolicy("Engine", "Shader")]
public interface IEngineGameThreadServices
{
    bool PostAction(Action action);
    bool PostWindowConfiguration(WindowSettingsChange change);
    bool PostInputEvent(PlatformInputEvent inputEvent);
    void Wake();
    void Bind(
        Func<Action, bool>               postAction,
        Func<WindowSettingsChange, bool> postWindowConfiguration,
        Func<PlatformInputEvent, bool>   postInputEvent,
        Action                           wake
        );
}
