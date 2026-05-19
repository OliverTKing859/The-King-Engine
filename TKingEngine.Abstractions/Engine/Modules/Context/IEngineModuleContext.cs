using TKingEngine.Abstractions.Engine.Modules;

namespace TKingEngine.Abstractions.Engine.Modules.Context
{
    public interface IEngineModuleContext
    {
        TModule Get<TModule>() where TModule : class, IEngineModule;

        bool TryGet<TModule>(out TModule? module) where TModule : class, IEngineModule;

        bool Has<TModule>() where TModule : class, IEngineModule;
    }
}
