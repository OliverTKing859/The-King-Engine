using TKingEngine.Internal.Composition.Service;

namespace TKingEngine.Composition.Registry.Services
{
    /// <summary>
    ///     🤝 Contract for infrastructure and engine-wide services
    ///     into the engine service container during composition.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the gateway for service registration. Registered services are later
    ///         resolved at runtime through the corresponding service context.
    ///     </para>
    /// </remarks>
    public interface IServiceRegistry
    {
        /// <summary>
        ///     📜 Registers a service instance under its specified service type.
        /// </summary>
        /// <typeparam name="TService">Type of the service contract or implementation to register.</typeparam>
        /// <param name="instance">🧷 <i>The service instance to register.</i></param>
        void Register<TService>(TService instance) where TService : class, IService;
    }
}
