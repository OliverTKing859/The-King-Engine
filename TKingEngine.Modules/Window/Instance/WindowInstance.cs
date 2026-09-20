using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window;
using TKingEngine.Modules.Window.Facade;
using TKingEngine.Modules.Window.State;

namespace TKingEngine.Modules.Window.Instance
{
    /// <summary>Owns the state and resources belonging to one concrete window.</summary>
    internal sealed class WindowInstance : IDisposable
    {
        private readonly IWindowResource resource;

        public WindowId Id { get; }
        public IWindowContext Context => resource.Context;
        public WindowFacade Facade { get; }
        public IWindow Window => Facade;
        public WindowRuntimeState RuntimeState { get; }
        public WindowBaseline Baseline { get; }

        public WindowInstance(IWindowResource resource)
        {
            this.resource = resource ?? throw new ArgumentNullException(nameof(resource));
            Id = resource.Id;
            Facade = new WindowFacade(resource.Window);
            RuntimeState = new WindowRuntimeState(resource.Window.Size, resource.Window.Mode);
            Baseline = new WindowBaseline(resource.Window.Size);
        }

        /// <summary>Requests closure without removing the instance from its registry.</summary>
        internal void RequestClose() => Facade.Close();

        public void Dispose() => resource.Dispose();
    }
}
