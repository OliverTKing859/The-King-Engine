using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Config;

using TKingEngine.Modules.Window.Registry;

namespace TKingEngine.Modules.Window.Instance
{
    /// <summary>Creates and removes Window instances through an injected resource factory.</summary>
    internal sealed class WindowInstanceFactory
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IWindowRegistry                                     _registry;
        private readonly Func<WindowCreationData, WindowId, IWindowResource> _resourceFactory;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowInstanceFactory(
            IWindowRegistry                                     registry,
            Func<WindowCreationData, WindowId, IWindowResource> resourceFactory
            )
        {
            this._registry        = registry        ?? throw new ArgumentNullException(nameof(registry));
            this._resourceFactory = resourceFactory ?? throw new ArgumentNullException(nameof(resourceFactory));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowInstance Create(WindowCreationData creation)
        {
            ArgumentNullException.ThrowIfNull(creation);

            return _registry.Create(id => _resourceFactory(creation, id));
        }

        public bool CloseAndRemove(WindowId id)
        {
            if (!_registry.Close(id))
                return false;

            return _registry.Remove(id);
        }
    }
}
