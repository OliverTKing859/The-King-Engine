namespace TKingEngine.Composition.Registry.Services
{
    /// <summary>
    ///     ⚙️ Defines a registry for registering module-level services
    ///     into the engine service container.
    /// </summary>
    public interface IModuleServiceRegistry
    {
        /// <summary>
        ///     📦 Registers a service instance under its service type.
        /// </summary>
        /// <typeparam name="TService">
        ///     Type of the service to register.
        /// </typeparam>
        /// <param name="instance">
        ///     Instance of the service to register.
        /// </param>
        void Register<TService>(TService instance)
            where TService : class;
    }
}
