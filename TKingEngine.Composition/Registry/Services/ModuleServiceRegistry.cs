using TKingEngine.Composition.Services;

namespace TKingEngine.Composition.Registry.Services
{
    public class ModuleServiceRegistry : IModuleServiceRegistry
    {
        private readonly ModuleServices services;

        public ModuleServiceRegistry(ModuleServices services)
        {
            this.services = services;
        }

        public void Register<TService>(TService instance)
            where TService : class
        {
            services.Services[typeof(TService)] = instance;
        }
    }
}
