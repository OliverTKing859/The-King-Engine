using TKingEngine.Composition.Context.Services;

using TKingEngine.Internal.Composition.Service;

namespace TKingEngine.Composition.Registry.Services
{
    /// <summary>
    ///     🧱 Concrete write-only implementation of <see cref="IServiceRegistry"/> responsible
    ///     for populating the engine <see cref="ServiceContext"/> with service instances.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as the central registry endpoint during composition. Holds a reference to
    ///         the underlying service context and stores instances mapped by their runtime type.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IServiceRegistry"/>
    ///         <seealso cref="ServiceContext"/>
    ///     </para>
    /// </remarks>
    public class ServiceRegistry : IServiceRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧺 <i>Internal service shared runtime service registry context storing registered service instances.</i></summary>
        private readonly ServiceContext services;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="ServiceRegistry"/> class
        ///     bound to the specified service context.
        /// </summary>
        /// <param name="services">🧺 <i>The internal service context used for registration.</i></param>
        public ServiceRegistry(ServiceContext services)
        {
            this.services = services;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SERVICE REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Register<TService>(TService instance) where TService : class, IService
        {
            services.Services[typeof(TService)] = instance;
        }
    }
}
