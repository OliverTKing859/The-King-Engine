namespace TKingEngine.Internal.Core.ImGui;

public readonly record struct ImGuiVertex(
    float PositionX,
    float PositionY,
    float U,
    float V,
    uint Color);

public readonly record struct ImGuiClipRect(
    float Left,
    float Top,
    float Right,
    float Bottom);

public readonly record struct ImGuiDrawCommand(
    int ElementCount,
    int IndexOffset,
    int VertexOffset,
    ImGuiTextureHandle Texture,
    ImGuiClipRect ClipRect);

/// <summary>Immutable API-neutral ImGui data transferred to the Graphics layer.</summary>
public sealed record ImGuiFrameSnapshot(
    uint Width,
    uint Height,
    IReadOnlyList<ImGuiVertex> Vertices,
    IReadOnlyList<ushort> Indices,
    IReadOnlyList<ImGuiDrawCommand> Commands,
    byte[] FontAtlasRgba,
    uint FontAtlasWidth,
    uint FontAtlasHeight,
    ulong FontAtlasGeneration);
