using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Pipeline;

namespace TKingEngine.Neutral.Graphics.Binding.Buffer
{
    /// <summary>
    ///     Backend-neutral geometry binding for the buffers and vertex layout required by a mesh draw.
    /// </summary>
    public sealed record class GraphicsBufferBinding(
        GraphicsBuffer       VertexBuffer,
        GraphicsBuffer?      IndexBuffer,
        GraphicsVertexLayout VertexLayout
        );
}
