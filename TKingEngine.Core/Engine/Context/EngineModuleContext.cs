using TKingEngine.Abstractions.Engine.Modules;
using TKingEngine.Abstractions.Engine.Modules.Context;

namespace TKingEngine.Core.Engine
{
    /// <summary>
    ///     Runtime module registry that provides type-based access
    ///     to engine modules during execution.
    /// </summary>
    /// <remarks>
    ///     Modules are registered during engine bootstrap and accessed
    ///     during runtime via generic lookup methods.
    ///     
    ///     ⚠️ Main-thread only.
    ///     Coordinates the engine execution pipeline and lifecycle dispatch.
    /// </remarks>
    public class EngineModuleContext : IEngineModuleContext
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Registered engine modules indexed by type
        private readonly Dictionary<Type, IEngineModule> engineModules = new();

        // ════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers a module instance into the runtime context.
        /// </summary>
        /// <typeparam name="TModule">Module type.</typeparam>
        /// <param name="module">Module instance.</param>
        public void Register<TModule>(TModule module)
            where TModule : class, IEngineModule
        {
            engineModules[typeof(TModule)] = module;
        }

        // ════════════════════════════════════════════════════════════
        // RESOLUTION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public TModule Get<TModule>() where TModule : class, IEngineModule
        {
            if (engineModules.TryGetValue(typeof(TModule), out var m))
                return (TModule)m;

            throw new InvalidOperationException(
                $"CORE:ModuleContext '{typeof(TModule).Name}' Not registered."
            );
        }

        /// <inheritdoc />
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

        /// <inheritdoc />
        public bool Has<TModule>() where TModule : class, IEngineModule
            => engineModules.ContainsKey(typeof(TModule));
    }
}
