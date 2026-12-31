using Xunit;

using TKingEngine.Internal.Core.Overlay;

namespace TKingEngine.Tests.Modules.Renderer;

/// <summary>
///     Verifies the overlay draw command texture handle semantics and the
///     <see cref="OverlayTextureHandle"/> value contract used by the renderer
///     to route per-command texture resources.
/// </summary>
public sealed class OverlayTextureRoutingTests
{
    // ════════════════════════════════════════════════════════════════════════════════
    // OVERLAY TEXTURE HANDLE CONTRACT
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void FontAtlas_HasNonZeroValue()
    {
        // ═══ Zero is the sentinel for "no texture" in ImGui; FontAtlas must be non-zero.
        Assert.NotEqual(0UL, OverlayTextureHandle.FontAtlas.Value);
    }

    [Fact]
    public void FontAtlas_EqualsSelf()
    {
        Assert.Equal(OverlayTextureHandle.FontAtlas, OverlayTextureHandle.FontAtlas);
    }

    [Fact]
    public void FontAtlas_NotEqualToOtherHandle()
    {
        var other = new OverlayTextureHandle(99UL);
        Assert.NotEqual(OverlayTextureHandle.FontAtlas, other);
    }

    [Fact]
    public void HandleEquality_UsesValue()
    {
        var a = new OverlayTextureHandle(42UL);
        var b = new OverlayTextureHandle(42UL);
        var c = new OverlayTextureHandle(43UL);

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // OVERLAY DRAW COMMAND TEXTURE FIELD
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void OverlayDrawCommand_WithFontAtlasHandle_PreservesHandle()
    {
        var command = new OverlayDrawCommand(
            ElementCount:  6,
            IndexOffset:   0,
            VertexOffset:  0,
            Texture:       OverlayTextureHandle.FontAtlas,
            ClipRect:      new OverlayClipRect(
                0,
                0,
                100,
                100
                )
            );

        Assert.Equal(OverlayTextureHandle.FontAtlas, command.Texture);
    }

    [Fact]
    public void OverlayDrawCommand_WithCustomHandle_PreservesHandle()
    {
        var customHandle = new OverlayTextureHandle(1234UL);
        var command = new OverlayDrawCommand(
            ElementCount:  6,
            IndexOffset:   0,
            VertexOffset:  0,
            Texture:       customHandle,
            ClipRect:      new OverlayClipRect(
                0,
                0,
                100,
                100
                )
            );

        Assert.Equal(customHandle, command.Texture);
        Assert.NotEqual(OverlayTextureHandle.FontAtlas, command.Texture);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // OVERLAY FRAME SNAPSHOT HANDLES ARE CORRECTLY PROPAGATED
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void OverlayFrameSnapshot_PreservesAllCommandTextureHandles()
    {
        var commands = new[]
        {
            new OverlayDrawCommand(
                6,
                0,
                0,
                OverlayTextureHandle.FontAtlas,
                new OverlayClipRect(
                    0,
                    0,
                    50,
                    50
                    )
                ),
            new OverlayDrawCommand(
                6,
                6,
                0,
                new OverlayTextureHandle(99UL),
                new OverlayClipRect(
                    50,
                    0,
                    100,
                    50
                    )
                ),
        };

        var snapshot = new OverlayFrameSnapshot(
            Width:              100,
            Height:             100,
            Vertices:           Array.Empty<OverlayVertex>(),
            Indices:            Array.Empty<ushort>(),
            Commands:           commands,
            FontAtlasRgba:      Array.Empty<byte>(),
            FontAtlasWidth:     0,
            FontAtlasHeight:    0,
            FontAtlasGeneration: 1
            );

        Assert.Equal(OverlayTextureHandle.FontAtlas, snapshot.Commands[0].Texture);
        Assert.Equal(new OverlayTextureHandle(99UL), snapshot.Commands[1].Texture);
    }

    [Fact]
    public void FontAtlasHandle_DistinguishedFromCustomHandle_ByValueEquality()
    {
        // ═══ Verify the routing predicate used in the renderer: FontAtlas vs. custom.
        var fontAtlas = OverlayTextureHandle.FontAtlas;
        var custom    = new OverlayTextureHandle(2UL);

        bool isFontAtlas1 = fontAtlas == OverlayTextureHandle.FontAtlas;
        bool isFontAtlas2 = custom    == OverlayTextureHandle.FontAtlas;

        Assert.True(isFontAtlas1, "FontAtlas handle should identify as FontAtlas.");
        Assert.False(isFontAtlas2, "Custom handle must not identify as FontAtlas.");
    }
}
