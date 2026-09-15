using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window;
using TKingEngine.Modules.Window.Context;
using TKingEngine.Modules.Window.Facade;

namespace TKingEngine.Modules.Window.Instance
{
    /// <summary>Owns the state and resources belonging to one concrete window.</summary>
    internal sealed class WindowInstance : IDisposable
    {
        private readonly IWindowResource resource;

        public WindowId Id { get; }
        public WindowContext Context { get; }
        public WindowFacade Facade { get; }
        public IWindow Window => Facade;

        public WindowInstance(IWindowResource resource)
        {
            this.resource = resource ?? throw new ArgumentNullException(nameof(resource));
            Id = resource.Id;
            Context = new WindowContext(resource.Context);
            Facade = new WindowFacade(resource.Window);
        }

        public void Dispose() => resource.Dispose();
    }
}
