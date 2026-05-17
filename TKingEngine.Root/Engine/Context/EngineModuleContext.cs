using TKingEngine.Abstractions.Core.Engine.Module;
using TKingEngine.Abstractions.Core.Engine.Module.Context;

namespace TKingEngine.Core.Engine
{
    public class EngineModuleContext : IEngineModuleContext
    {
        private readonly Dictionary<Type, IEngineModule> engineModules = new();

        internal void Register<TModule>(TModule module)
            where TModule : class, IEngineModule
        {
            engineModules[typeof(TModule)] = module;
        }

        public TModule Get<TModule>() where TModule : class, IEngineModule
        {
            if (engineModules.TryGetValue(typeof(TModule), out var m))
                return (TModule)m;

            throw new InvalidOperationException(
                $"[ENGINE.CORE][MODULE] '{typeof(TModule).Name}' Not registered."
            );
        }

        public bool TryGet<TModule>(out TModule? module)
            where TModule : class, IEngineModule
        {
            if (engineModules.TryGetValue(typeof(TModule), out var raw))
            {
                module = (TModule)raw;
                return true;
            }

            module = default;
            return false;
        }

        public bool Has<TModule>() where TModule : class, IEngineModule
            => engineModules.ContainsKey(typeof(TModule));
    }
}
