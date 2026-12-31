namespace TKingEngine.Internal.Core.Overlay;

public readonly record struct OverlayVertex(
    float PositionX,
    float PositionY,
    float U,
    float V,
    uint  Color
    );

public readonly record struct OverlayClipRect(
    float Left,
    float Top,
    float Right,
    float Bottom
    );

public readonly record struct OverlayDrawCommand(
    int                  ElementCount,
    int                  IndexOffset,
    int                  VertexOffset,
    OverlayTextureHandle Texture,
    OverlayClipRect      ClipRect
    );

/// <summary>
///     Immutable API-neutral overlay draw data transferred to the Graphics layer.
///     <see cref="Vertices"/> and <see cref="Indices"/> are <see cref="ReadOnlyMemory{T}"/>
///     backed by arrays owned by the snapshot; they can be reinterpreted as bytes
///     without copying.
/// </summary>
public sealed record OverlayFrameSnapshot(
    uint                              Width,
    uint                              Height,
    ReadOnlyMemory<OverlayVertex>     Vertices,
    ReadOnlyMemory<ushort>            Indices,
    IReadOnlyList<OverlayDrawCommand> Commands,
    byte[]                            FontAtlasRgba,
    uint                              FontAtlasWidth,
    uint                              FontAtlasHeight,
    ulong                             FontAtlasGeneration
    );
