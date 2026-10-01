using TKingEngine.Graphics.Binding;
using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.Graphics.Commands
{
    /// <summary>
    /// Backend-neutral draw request produced by the renderer.
    /// </summary>
    internal readonly record struct GraphicsDrawCommand(
        uint                    VertexCount,
        uint                    IndexCount,
        GraphicsBinding?        Binding,
        Mat4x4<float>           Model,
        Mat4x4<float>           View,
        Mat4x4<float>           Projection,
        Mat4x4<float>           ViewProjection,
        GraphicsOverlayCommand? Overlay = null);
}
