using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Modules.Window.Registry;

namespace TKingEngine.Modules.Window.Instance
{
    /// <summary>Creates and removes Window instances through an injected resource factory.</summary>
    internal sealed class WindowInstanceFactory
    {
        private readonly IWindowRegistry registry;
        private readonly Func<WindowCreationData, WindowId, IWindowResource> resourceFactory;

        public WindowInstanceFactory(
            IWindowRegistry registry,
            Func<WindowCreationData, WindowId, IWindowResource> resourceFactory)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            this.resourceFactory = resourceFactory ?? throw new ArgumentNullException(nameof(resourceFactory));
        }

        public WindowInstance Create(WindowCreationData creation)
        {
            ArgumentNullException.ThrowIfNull(creation);
            return registry.Create(id => resourceFactory(creation, id));
        }

        public bool CloseAndRemove(WindowId id)
        {
            if (!registry.Close(id))
                return false;

            return registry.Remove(id);
        }
    }
}
