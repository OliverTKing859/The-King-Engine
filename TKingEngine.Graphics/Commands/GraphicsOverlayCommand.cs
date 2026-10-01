using TKingEngine.Internal.Core.ImGui;

namespace TKingEngine.Graphics.Commands;

/// <summary>API-neutral indexed overlay draw command.</summary>
internal readonly record struct GraphicsOverlayCommand(
    uint                ElementCount,
    uint                IndexOffset,
    int                 VertexOffset,
    ImGuiTextureHandle  Texture,
    GraphicsScissor     Scissor,
    GraphicsIndexFormat IndexFormat
);

internal readonly record struct GraphicsScissor(
    int  X,
    int  Y,
    uint Width,
    uint Height
);

internal enum GraphicsIndexFormat
{
    UInt16,
    UInt32
}
