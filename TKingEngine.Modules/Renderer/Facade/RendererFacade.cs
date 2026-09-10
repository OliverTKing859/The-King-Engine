using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Renderer;

using TKingEngine.Modules.Renderer.Manager;

namespace TKingEngine.Modules.Renderer.Facade
{
    /// <summary>
    ///     Public renderer boundary forwarding game render intents to the internal queue.
    /// </summary>
    internal sealed class RendererFacade : IRenderer
    {
        private readonly IRendererManager manager;

        public RendererFacade(IRendererManager manager)
        {
            ArgumentNullException.ThrowIfNull(manager);

            this.manager = manager;
        }

        public void Submit(IMesh mesh, IMaterial material)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(material);

            manager.Enqueue(mesh, material);
        }
    }
}
