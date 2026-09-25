using TKingEngine.Graphics.Resources;

using TKingEngine.Graphics.Pipeline;

namespace TKingEngine.Graphics.Binding
{
    /// <summary>
    ///     Describes a backend-neutral GPU resource binding concept used by higher graphics infrastructure layers.
    /// </summary>
    internal abstract record class GraphicsBinding;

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
