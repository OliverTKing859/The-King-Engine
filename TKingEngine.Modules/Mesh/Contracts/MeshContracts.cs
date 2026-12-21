using TKingEngine.API.Module.Mesh;

using TKingEngine.Neutral.Graphics.Binding.Buffer;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Mesh.Data;

namespace TKingEngine.Modules.Mesh.Contracts;

[ModuleContractPolicy("Mesh", "Composition")]
public interface IMeshContract
{
    IMesh Mesh { get; }
}

[ModuleContractPolicy("Mesh", "Renderer", "Composition")]
public interface IMeshRenderDataProvider
{
    MeshData CaptureRenderData(IMesh mesh);
    GraphicsBufferBinding CreateBinding(MeshData meshData);
}
