using TKingEngine.API.Module.Mesh;
using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Mesh.Data;

namespace TKingEngine.Modules.Mesh.Contracts;

[ModuleContractPolicy("Mesh", "Composition")]
internal interface IMeshContract
{
    IMesh Mesh { get; }
}

[ModuleContractPolicy("Mesh", "Renderer", "Composition")]
internal interface IMeshRenderDataProvider
{
    MeshData CaptureRenderData(IMesh mesh);
    GraphicsBufferBinding CreateBinding(MeshData meshData);
}
