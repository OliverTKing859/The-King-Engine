using TKingEngine.Composition.Services;

namespace TKingEngine.Composition.Registry.Services
{
    /// <summary>
    ///     ⚙️ Central registry responsible for registering module-level services
    ///     into the engine service container.
    /// </summary>
    public class ModuleServiceRegistry : IModuleServiceRegistry
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Internal service container used to store and resolve engine services.
        /// </summary>
        private readonly ModuleServices services;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the ModuleServiceRegistry class.
        /// </summary>
        /// <param name="services">
        ///     The internal module service container used for registration.
        /// </param>
        public ModuleServiceRegistry(ModuleServices services)
        {
            this.services = services;
        }

        // ════════════════════════════════════════════════════════════
        // SERVICE REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Register<TService>(TService instance)
            where TService : class
        {
            services.Services[typeof(TService)] = instance;
        }
    }
}
