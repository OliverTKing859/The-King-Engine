using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Graphics.Manager;
using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Modules.Texture.Domain;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.Mathematics.Albredo;
using TKingEngine.API.Module.Texture;
using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Connects the engine render cycle to a neutral graphics frame sink.
    /// </summary>
    internal interface IRendererManager : IRenderable, IGameFramePreparable, IDisposable
    {
        void Shutdown();

        void Attach(IGraphicsManager graphics);

        void AttachDiagnosticsSink(IEngineDiagnosticsSink sink);

        void AttachOverlayFrameSource(IOverlayFrameSource source);

        void AttachThreadingContext(IEngineThreadingContext threading);

        void Enqueue(IMesh mesh, IMaterial material, Mat4x4<float> model);

        void AttachMeshDataCapture(Func<IMesh, MeshData> capture);

        void AttachMeshBindingFactory(Func<MeshData, GraphicsBufferBinding> bindingFactory);

        void AttachTextureDataCapture(Func<ITexture, TextureRenderData> capture);

        void AttachMaterialResourceSetFactory(
            Func<IReadOnlyDictionary<string, TextureRenderData>, GraphicsResourceSet?> factory);

        void AttachShaderArtifactResolver(Func<string, ShaderStage, CompiledShaderArtifact> resolver);
        void AttachShaderArtifactIdResolver(Func<ShaderArtifactId, CompiledShaderArtifact?> resolver);
    }
}
