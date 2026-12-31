using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Config;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Modules.Configuration.Contracts;

[ModuleContractPolicy("Configuration", "Window", "Input", "Graphics", "Composition")]
public interface IConfigurationContracts
{
    IConfig Configuration { get; }
    void PersistSection(string section, IReadOnlyDictionary<string, object?> values);
    void PersistGameSettings(IGameConfiguration configuration);
    void BindRuntime(
        IEngineThreadingContext threading,
        IEngineWorkerPool       workerPool,
        Action                  wakeGameThread
        );
    RuntimeSettingsChangeResult PersistGameSettings(IGame game);
    void ApplyPendingGameChanges();
}
