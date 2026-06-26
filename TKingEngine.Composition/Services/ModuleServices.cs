using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Composition.Lifecycle;

namespace TKingEngine.Composition.Services
{
    /// <summary>
    ///     Runtime service registry that provides type-based access
    ///     to Infrastructure-level submodules during execution.
    /// </summary>
    /// <remarks>
    ///     Submodules are registered via <see cref="IModuleServiceRegistry"/>
    ///     during composition and accessed during runtime via generic lookup.
    /// </remarks>
    public class ModuleServices : IModuleServices
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Module;
        // ═══ Logging Context
        private static readonly string      LogContext = "ModuleService";

        // ═══ Registered engine modules indexed by type
        internal Dictionary<Type, object> Services { get; } = new();

        public ModuleServices(
            ILogger logger
            )
        {
            this.logger = logger;
        }

        public TService Get<TService>()
            where TService : class
        {
            var type = typeof(TService);

            if (!Services.TryGetValue(type, out var s))
            {
                logger.Error(LogCategory, LogContext, $"'{type.Name}' Not registered.");
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} '{type.Name}' Not registered.");
            }

            return (TService)s;
        }
        public bool TryGet<TService>(out TService? service)
                    where TService : class
        {
            if (Services.TryGetValue(typeof(TService), out var raw))
            {
                service = (TService)raw;
                return true;
            }

            service = default;
            return false;
        }

        public bool Has<TService>()
            where TService : class
            => Services.ContainsKey(typeof(TService)
            );
    }
}
