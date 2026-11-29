using TKingEngine.Graphics.Pipeline;
using TKingEngine.Graphics.Resources;

namespace TKingEngine.Graphics.Binding.Buffer
{
    /// <summary>
    ///     Backend-neutral geometry binding for the buffers and vertex layout required by a mesh draw.
    /// </summary>
    internal sealed record class GraphicsBufferBinding(
        GraphicsBuffer       VertexBuffer,
        GraphicsBuffer?      IndexBuffer,
        GraphicsVertexLayout VertexLayout
        );
}
