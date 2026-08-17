using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Composition.Service;

namespace TKingEngine.Composition.Context.Services
{
    /// <summary>
    ///     🧱 Concrete runtime lookup registry implementation of <see cref="IServiceContext"/>
    ///     managing type-safe infrastructure and utility service resolution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧭 Stores and maps registered service instances by their object type. Services are
    ///         registered during engine initialization and queried at runtime via general lookup.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IServiceContext"/>
    ///     </para>
    /// </remarks>
    public class ServiceContext : IServiceContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Module;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext = "ServiceContext";

        /// <summary>🧺 <i>Registered engine services indexed by their runtime type.</i></summary>
        internal Dictionary<Type, IService> Services { get; } = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="ServiceContext"/> class
        ///     with the required logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logger instance used for service resolution diagnostics and error handling.</i></param>
        public ServiceContext(ILogger logger)
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SERVICE RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <returns>The registered service instance of type <typeparamref name="TService"/>.</returns>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the requested service is not registered.
        /// </exception>
        public TService Get<TService>() where TService : class, IService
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <returns><b>True</b> if the service exists within the registry; otherwise, <b>false</b>.</returns>
        public bool TryGet<TService>(out TService? service) where TService : class, IService
        {
            if (Services.TryGetValue(typeof(TService),out var raw))
            {
                service = (TService)raw;

                return true;
            }

            service = default;

            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <returns><b>True</b> if the service is registered; otherwise, <b>false</b>.</returns>
        public bool Has<TService>() where TService : class, IService
            => Services.ContainsKey(typeof(TService));
    }
}
