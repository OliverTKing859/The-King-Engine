namespace TKingEngine.Composition.Services
{
    /// <summary>
    ///     ⚙️ Provides type-based access to registered module services
    ///     during runtime execution.
    /// </summary>
    public interface IModuleServices
    {
        /// <summary>
        ///     🔄 Retrieves a registered service by its type.
        /// </summary>
        /// <typeparam name="TService">
        ///     Type of the service to retrieve.
        /// </typeparam>
        /// <returns>
        ///     The registered service instance.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the requested service is not registered.
        /// </exception>
        TService Get<TService>()
            where TService : class;

        /// <summary>
        ///     🔍 Attempts to retrieve a registered service without throwing.
        /// </summary>
        /// <typeparam name="TService">
        ///     Type of the service to retrieve.
        /// </typeparam>
        /// <param name="service">
        ///     Output parameter containing the service instance if found.
        /// </param>
        /// <returns>
        ///     True if the service exists; otherwise false.
        /// </returns>
        bool TryGet<TService>(out TService? service)
            where TService : class;

        /// <summary>
        ///     📦 Checks whether a service of the specified type is registered.
        /// </summary>
        /// <typeparam name="TService">
        ///     Type of the service to check.
        /// </typeparam>
        /// <returns>
        ///     True if the service is registered; otherwise false.
        /// </returns>
        bool Has<TService>()
            where TService : class;
    }
}
