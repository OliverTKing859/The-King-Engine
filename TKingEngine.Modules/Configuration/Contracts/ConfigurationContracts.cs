using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Config;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Modules.Configuration.Contracts;

[ModuleServiceContract("Configuration", "Window", "Input", "Graphics", "Composition")]
internal interface IConfigurationServices
{
    IConfig Configuration { get; }
    void PersistSection(string section, IReadOnlyDictionary<string, object?> values);
    void PersistGameSettings(IGameConfiguration configuration);
}

[ModuleServiceContract("Configuration", "Composition")]
internal interface IConfigurationRuntimeServices : IConfigurationServices
{
    void ApplyPendingGameChanges();
    void BindRuntime(IEngineThreadingContext threading, IEngineWorkerPool workerPool, Action wakeGameThread);
    RuntimeSettingsChangeResult PersistGameSettings(IGame game);
}
