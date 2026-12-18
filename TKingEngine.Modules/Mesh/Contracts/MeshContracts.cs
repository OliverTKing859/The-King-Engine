using TKingEngine.API.Module.Mesh;
using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Mesh.Data;

namespace TKingEngine.Modules.Mesh.Contracts;

[ModuleServiceContract("Mesh", "Composition")]
internal interface IMeshServices
{
    IMesh Mesh { get; }
}

[ModuleServiceContract("Mesh", "Renderer", "Composition")]
internal interface IMeshRenderDataProvider
{
    MeshData CaptureRenderData(IMesh mesh);
    GraphicsBufferBinding CreateBinding(MeshData meshData);
}
