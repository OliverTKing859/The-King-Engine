using TKingEngine.API.Graphics;

using TKingEngine.Modules.Graphics.Manager;

namespace TKingEngine.Modules.Graphics.Facade
{
    /// <summary>
    ///     Controlled public view of the active graphics subsystem.
    /// </summary>
    internal sealed class GraphicsFacade : IGraphics
    {
        private readonly IGraphicsManager manager;

        public string BackendName => manager.BackendName;

        public bool IsInitialized => manager.IsInitialized;

        public GraphicsFacade(IGraphicsManager manager)
        {
            ArgumentNullException.ThrowIfNull(manager);
            this.manager = manager;
        }
    }
}
