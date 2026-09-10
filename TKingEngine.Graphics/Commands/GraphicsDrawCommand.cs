using TKingEngine.Graphics.Binding;

namespace TKingEngine.Graphics.Commands
{
    /// <summary>
    /// Backend-neutral draw request produced by the renderer.
    /// </summary>
    internal readonly record struct GraphicsDrawCommand(
        uint VertexCount,
        uint IndexCount,
        GraphicsBinding? Binding);
}
