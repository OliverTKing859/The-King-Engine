using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Core.Engine.Module.Context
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
    public sealed class ModuleContext : IModuleContext
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Module;
        // ═══ Logging Context
        private static readonly string      LogContext  = "ModuleContext";

        // ═══ Registered engine modules indexed by type
        private readonly Dictionary<Type, IModule> modules = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the Module registry.
        /// </summary>
        /// <param name="logger">
        ///     Engine-wide logger used for diagnostic output during module resolution.
        /// </param>
        public ModuleContext(
            ILogger logger
            )
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers a module instance into the runtime context.
        /// </summary>
        /// <typeparam name="TModule">
        ///     Module type.
        /// </typeparam>
        /// <param name="runtimeModule">
        ///     Module instance.
        /// </param>
        public void Register<TModule>(
            TModule runtimeModule
            )
            where TModule : class, IModule
        {
            modules[typeof(TModule)] = runtimeModule;
        }

        // ════════════════════════════════════════════════════════════
        // RESOLUTION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public TModule Get<TModule>()
            where TModule : class, IModule
        {
            var type = typeof(TModule);

            if (!modules.TryGetValue(type, out var m))
            {
                string typeName = type.Name;

                logger.Error(
                    LogCategory,
                    LogContext,
                    $"'{typeName}' Not registered."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} '{typeName}' Not registered."
                );
            }

            return (TModule)m;
        }

        /// <inheritdoc />
        public bool TryGet<TModule>(out TModule? runtimeModule)
            where TModule : class, IModule
        {
            if (modules.TryGetValue(typeof(TModule), out var raw))
            {
                runtimeModule = (TModule)raw;
                return true;
            }

            runtimeModule = default;
            return false;
        }

        /// <inheritdoc />
        public bool Has<TModule>()
            where TModule : class, IModule
            => modules.ContainsKey(typeof(TModule));
    }
}
