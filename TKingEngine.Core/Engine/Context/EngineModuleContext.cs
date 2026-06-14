using TKingEngine.Abstractions.Engine.Core.Context;
using TKingEngine.Abstractions.Engine.Core.Features;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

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
    public sealed class EngineModuleContext : IEngineModuleContext
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly ILogger            logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Core;
        // ═══ Logging Context
        private static readonly string      LogContext  = "EngineModuleContext";

        // ═══ Registered engine modules indexed by type
        private readonly Dictionary<Type, IEngineFeatures> engineModules = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public EngineModuleContext(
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
        /// <param name="module">
        ///     Module instance.
        /// </param>
        public void Register<TModule>(TModule module)
            where TModule : class, IEngineFeatures
        {
            engineModules[typeof(TModule)] = module;
        }

        // ════════════════════════════════════════════════════════════
        // RESOLUTION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public TModule Get<TModule>() where TModule : class, IEngineFeatures
        {
            var type = typeof(TModule);

            if (!engineModules.TryGetValue(type, out var m))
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
        public bool TryGet<TModule>(out TModule? module)
            where TModule : class, IEngineFeatures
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
        public bool Has<TModule>() where TModule : class, IEngineFeatures
            => engineModules.ContainsKey(typeof(TModule));
    }
}
