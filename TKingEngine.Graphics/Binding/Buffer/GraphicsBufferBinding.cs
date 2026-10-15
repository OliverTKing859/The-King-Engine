using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Pipeline;
using TKingEngine.Graphics.Resources;

namespace TKingEngine.Graphics.Binding.Buffer
{
    /// <summary>
    ///     Backend-neutral binding for the buffers required by a non-indexed or indexed mesh draw.
    /// </summary>
    internal sealed record class GraphicsBufferBinding(
        GraphicsBuffer       VertexBuffer,
        GraphicsBuffer?      IndexBuffer,
        uint                 VertexCount,
        uint                 IndexCount,
        GraphicsVertexLayout VertexLayout,
        GraphicsResourceSet? Resources  = null,
        string               ShaderPath = ""
        ) : GraphicsBinding;
}
