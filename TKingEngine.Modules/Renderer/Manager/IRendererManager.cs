using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Modules.Graphics.Manager;
using TKingEngine.Graphics.Binding;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.Mathematics.Albredo;
using TKingEngine.API.Module.Texture;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Connects the engine render cycle to a neutral graphics frame sink.
    /// </summary>
    internal interface IRendererManager : IRenderable, IDisposable
    {
        void Attach(IGraphicsManager graphics);

        void Enqueue(IMesh mesh, IMaterial material, Mat4x4<float> model);

        void AttachMeshBindingFactory(Func<IMesh, GraphicsBinding> bindingFactory);

        void AttachMaterialResourceSetFactory(
            Func<IReadOnlyDictionary<string, ITexture>, GraphicsResourceSet?> factory);
    }
}
