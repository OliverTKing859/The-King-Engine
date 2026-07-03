using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Composition.Lifecycle;

namespace TKingEngine.Composition.Services
{
    /// <summary>
    ///     ⚙️ Runtime service registry providing type-safe access to
    ///     infrastructure-level engine modules during execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Services are registered during composition via
    ///         <see cref="IModuleServiceRegistry"/> and resolved at runtime
    ///         through generic lookup.
    ///     </para>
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

        // ═══ Registered engine modules indexed by their runtime type
        internal Dictionary<Type, object> Services { get; } = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the ModuleServices class.
        /// </summary>
        /// <param name="logger">
        ///     Logger used for runtime diagnostics and error reporting.
        /// </param>
        public ModuleServices(
            ILogger logger
            )
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // SERVICE RESOLUTION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public TService Get<TService>()
            where TService : class
        {
            var type = typeof(TService);

            if (!Services.TryGetValue(type, out var service))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Service '{type.Name}' is not registered."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Service '{type.Name}' is not registered."
                );
            }

            return (TService)service;
        }

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool TryGet<TService>(out TService? service)
                    where TService : class
        {
            if (Services.TryGetValue(
                typeof(TService),out var raw))
            {
                service = (TService)raw;

                return true;
            }

            service = default;
            return false;
        }

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool Has<TService>()
            where TService : class
            => Services.ContainsKey(
                typeof(
                TService
            )
        );
    }
}
