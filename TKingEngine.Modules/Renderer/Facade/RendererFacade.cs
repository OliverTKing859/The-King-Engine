using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Renderer;

using TKingEngine.Mathematics.Albredo;

using TKingEngine.Modules.Renderer.Manager;

namespace TKingEngine.Modules.Renderer.Facade
{
    /// <summary>
    ///     Public renderer boundary forwarding game render intents to the internal queue.
    /// </summary>
    internal sealed class RendererFacade : IRenderer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IRendererManager _manager;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RendererFacade(IRendererManager manager)
        {
            ArgumentNullException.ThrowIfNull(manager);

            this._manager = manager;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER SUBMISSION
        // ════════════════════════════════════════════════════════════════════════════════
        public void Submit(IMesh mesh, IMaterial material)
            => Submit(
                mesh,
                material,
                Mat4x4<float>.Identity
                );

        public void Submit(
            IMesh         mesh,
            IMaterial     material,
            Mat4x4<float> model
            )
        {
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(material);

            _manager.Enqueue(
                mesh,
                material,
                model
                );
        }
    }
}
