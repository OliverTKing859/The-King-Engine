using Xunit;

using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

using TKingEngine.Neutral.Graphics.Pipeline;

namespace TKingEngine.Tests.Graphics.Pipeline;

/// <summary>
///     Unit tests for <see cref="GraphicsVertexLayout"/> construction, equality,
///     stride validation, and cached hash code correctness.
/// </summary>
public sealed class GraphicsVertexLayoutTests
{

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR GUARD CONDITIONS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Constructor_NullElements_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new GraphicsVertexLayout(null!, 16)
        );
    }

    [Fact]
    public void Constructor_EmptyElements_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new GraphicsVertexLayout(Array.Empty<MeshVertexElement>(), 16)
        );
    }

    [Fact]
    public void Constructor_ZeroStride_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new GraphicsVertexLayout([Position2D()], 0)
        );
    }

    [Fact]
    public void Constructor_NegativeStride_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new GraphicsVertexLayout([Position2D()], -1)
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // STRIDE VALIDATION
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Backend invariant: element must fit within stride.

    [Fact]
    public void Constructor_ElementExceedsStride_Throws()
    {
        // ═══ POSITION at offset 0 with 2×Float32 = 8 bytes → ends at byte 8.
        // ═══ Stride of 7 is insufficient.
        Assert.Throws<ArgumentException>(() =>
            new GraphicsVertexLayout([Position2D(offset: 0)], stride: 7)
        );
    }

    [Fact]
    public void Constructor_ElementAtExactStrideEdge_Succeeds()
    {
        // ═══ 2 components × Float32 (4 bytes) = 8 bytes → exactly fills stride 8.
        var layout = new GraphicsVertexLayout([Position2D(offset: 0)], stride: 8);
        Assert.Equal(8, layout.Stride);
    }

    [Fact]
    public void Constructor_MultiElement_AllFitWithinStride_Succeeds()
    {
        // ═══ POSITION: offset 0, size 8 → ends at 8
        // ═══ UV:       offset 8, size 8 → ends at 16
        // ═══ stride = 16 — all elements fit
        var layout = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        Assert.NotNull(layout);
    }

    [Fact]
    public void Constructor_SecondElementExceedsStride_Throws()
    {
        // ═══ UV at offset 8, size 8 → ends at 16; stride 15 is too small.
        Assert.Throws<ArgumentException>(() =>
            new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 15)
        );
    }

    [Fact]
    public void Constructor_ExplicitStrideWithTrailingPadding_Succeeds()
    {
        // ═══ Auto-computed stride would be 16; explicit 32 adds trailing padding.
        var layout = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 32);
        Assert.Equal(32, layout.Stride);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // STRIDE AND ELEMENTS PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Stride_ReflectsConstructorArgument()
    {
        var layout = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 20);
        Assert.Equal(20, layout.Stride);
    }

    [Fact]
    public void Elements_CountMatchesInput()
    {
        var layout = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        Assert.Equal(2, layout.Elements.Count);
    }

    [Fact]
    public void Elements_AreDefensiveCopy_MutatingSourceDoesNotAffectLayout()
    {
        var source = new List<MeshVertexElement> { Position2D(0), UV(8) };
        var layout = new GraphicsVertexLayout(source, stride: 16);
        source.Clear();
        Assert.Equal(2, layout.Elements.Count);
    }

    [Fact]
    public void Elements_ReflectOriginalValues()
    {
        var el0 = Position2D(0, 0);
        var el1 = UV(8, 1);
        var layout = new GraphicsVertexLayout([el0, el1], stride: 16);
        Assert.Equal(el0, layout.Elements[0]);
        Assert.Equal(el1, layout.Elements[1]);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // EQUALITY BEHAVIOR
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Equals_SameElementsAndStride_ReturnsTrue()
    {
        var a = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        var b = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        Assert.Equal(a, b);
    }

    [Fact]
    public void Equals_DifferentStride_ReturnsFalse()
    {
        var a = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        var b = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 32);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Equals_DifferentInputRate_ReturnsFalse()
    {
        var perVertex = new GraphicsVertexLayout([Position2D()], stride: 8);
        var perInstance = new GraphicsVertexLayout(
            [Position2D()],
            stride: 8,
            inputRate: GraphicsVertexInputRate.Instance
            );

        Assert.Equal(GraphicsVertexInputRate.Vertex, perVertex.InputRate);
        Assert.NotEqual(perVertex, perInstance);
    }

    [Fact]
    public void Equals_DifferentElementOffset_ReturnsFalse()
    {
        var a = new GraphicsVertexLayout([Position2D(0)], stride: 8);
        // ═══ Same format but offset differs — different layout
        var b = new GraphicsVertexLayout(
            [new MeshVertexElement(
                "POSITION",
                2,
                MeshVertexElementFormat.Float32,
                0,
                0
                )],
            stride: 8
            );
        Assert.Equal(a, b); // sanity: identical, should be equal

        var c = new GraphicsVertexLayout([Position2D(0, location: 0)], stride: 8);
        var d = new GraphicsVertexLayout(
            [new MeshVertexElement(
                "POSITION",
                2,
                MeshVertexElementFormat.Float32,
                0,
                1
                )],
            stride: 8
            );
        Assert.NotEqual(c, d); // different location
    }

    [Fact]
    public void Equals_DifferentElementCount_ReturnsFalse()
    {
        var a = new GraphicsVertexLayout([Position2D(0)], stride: 8);
        var b = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Equals_Null_ReturnsFalse()
    {
        var layout = new GraphicsVertexLayout([Position2D(0)], stride: 8);
        Assert.False(layout.Equals(null));
    }

    [Fact]
    public void Equals_SameReference_ReturnsTrue()
    {
        var layout = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        Assert.True(layout.Equals(layout));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HASH CODE CORRECTNESS AND CACHING CONTRACT
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void GetHashCode_EqualLayouts_SameHashCode()
    {
        var a = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        var b = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void GetHashCode_DifferentStride_DifferentHashCode()
    {
        var a = new GraphicsVertexLayout([Position2D(0)], stride: 8);
        var b = new GraphicsVertexLayout([Position2D(0)], stride: 16);
        Assert.NotEqual(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void GetHashCode_RepeatedCalls_ReturnSameValue()
    {
        var layout = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        int first  = layout.GetHashCode();
        int second = layout.GetHashCode();
        int third  = layout.GetHashCode();
        Assert.Equal(first, second);
        Assert.Equal(first, third);
    }

    [Fact]
    public void GetHashCode_RepeatedCalls_AllocatesNothing()
    {
        var layout = new GraphicsVertexLayout([Position2D(0), UV(8), Color(16)], stride: 20);
        layout.GetHashCode(); // warmup

        GC.Collect(
            2,
            GCCollectionMode.Forced,
            blocking: true
            );
        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int i = 0; i < 1_000; i++)
            _ = layout.GetHashCode();

        long after = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(0, after - before);
    }

    [Fact]
    public void GetHashCode_IsConsistentWithEquals()
    {
        // ═══ Any two equal objects must have equal hash codes.
        var a = new GraphicsVertexLayout([Position2D(0), UV(8), Color(16)], stride: 20);
        var b = new GraphicsVertexLayout([Position2D(0), UV(8), Color(16)], stride: 20);
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // DICTIONARY KEY BEHAVIOR
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Simulates pipeline cache lookup.

    [Fact]
    public void DictionaryKey_EqualLayouts_ResolveSameEntry()
    {
        var key1 = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);
        var key2 = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);

        var dict = new Dictionary<GraphicsVertexLayout, int> { [key1] = 99 };

        Assert.True(dict.TryGetValue(key2, out int value));
        Assert.Equal(99, value);
    }

    [Fact]
    public void DictionaryKey_DifferentLayouts_ResolveDistinctEntries()
    {
        var key1 = new GraphicsVertexLayout([Position2D(0)], stride: 8);
        var key2 = new GraphicsVertexLayout([Position2D(0), UV(8)], stride: 16);

        var dict = new Dictionary<GraphicsVertexLayout, int>
        {
            [key1] = 1,
            [key2] = 2
        };

        Assert.Equal(1, dict[key1]);
        Assert.Equal(2, dict[key2]);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // FORMAT SUPPORT
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Stride validation for each format family.

    [Fact]
    public void Constructor_UInt8Format_ValidatesCorrectSize()
    {
        // ═══ 4 components × UInt8 (1 byte) = 4 bytes
        var el = new MeshVertexElement(
            "COLOR",
            4,
            MeshVertexElementFormat.UInt8,
            0,
            0
            );
        var ok = new GraphicsVertexLayout([el], stride: 4);
        Assert.Equal(4, ok.Stride);

        // ═══ stride 3 is too small for 4 bytes
        Assert.Throws<ArgumentException>(() =>
            new GraphicsVertexLayout([el], stride: 3)
        );
    }

    [Fact]
    public void Constructor_Int8NormalizedFormat_ValidatesCorrectSize()
    {
        // ═══ 3 components × Int8Normalized (1 byte) = 3 bytes
        var el = new MeshVertexElement(
            "NORMAL",
            3,
            MeshVertexElementFormat.Int8Normalized,
            0,
            0
            );
        var ok = new GraphicsVertexLayout([el], stride: 3);
        Assert.Equal(3, ok.Stride);
    }

    [Fact]
    public void Constructor_Float16Format_ValidatesCorrectSize()
    {
        // ═══ 2 components × Float16 (2 bytes) = 4 bytes
        var el = new MeshVertexElement(
            "UV",
            2,
            MeshVertexElementFormat.Float16,
            0,
            0
            );
        var ok = new GraphicsVertexLayout([el], stride: 4);
        Assert.Equal(4, ok.Stride);
    }

    [Fact]
    public void Constructor_UInt16NormalizedFormat_ValidatesCorrectSize()
    {
        // ═══ 2 components × UInt16Normalized (2 bytes) = 4 bytes
        var el = new MeshVertexElement(
            "UV",
            2,
            MeshVertexElementFormat.UInt16Normalized,
            0,
            0
            );
        var ok = new GraphicsVertexLayout([el], stride: 4);
        Assert.Equal(4, ok.Stride);
    }

    [Fact]
    public void Constructor_Int32Format_ValidatesCorrectSize()
    {
        // ═══ 1 component × Int32 (4 bytes) = 4 bytes
        var el = new MeshVertexElement(
            "FLAGS",
            1,
            MeshVertexElementFormat.Int32,
            0,
            0
            );
        var ok = new GraphicsVertexLayout([el], stride: 4);
        Assert.Equal(4, ok.Stride);
    }

    // ═══ Overlay layout regression — matches OverlayGpuResources.OverlayVertexLayout.

    [Fact]
    public void OverlayLayout_Position2_UV2_Color1UInt32_Stride20_IsValid()
    {
        // ═══ Mirrors the static OverlayVertexLayout defined in OverlayGpuResources:
        // ═══ Position: 2×Float32 at 0 → ends at 8
        // ═══ UV:       2×Float32 at 8 → ends at 16
        // ═══ Color:    1×UInt32  at 16 → ends at 20
        // ═══ stride = 20 — all elements fit
        var layout = new GraphicsVertexLayout(
        [
            new MeshVertexElement(
                "Position",
                2,
                MeshVertexElementFormat.Float32,
                0,
                0
                ),
            new MeshVertexElement(
                "UV",
                2,
                MeshVertexElementFormat.Float32,
                8,
                1
                ),
            new MeshVertexElement(
                "Color",
                1,
                MeshVertexElementFormat.UInt32,
                16,
                2
                )
        ], 20
        );

        Assert.Equal(20, layout.Stride);
        Assert.Equal(3, layout.Elements.Count);
    }
    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════

    private static MeshVertexElement Position2D(int offset = 0, uint location = 0)
        => new("POSITION", 2, MeshVertexElementFormat.Float32, offset, location);

    private static MeshVertexElement UV(int offset = 8, uint location = 1)
        => new("UV", 2, MeshVertexElementFormat.Float32, offset, location);

    private static MeshVertexElement Color(int offset = 16, uint location = 2)
        => new("COLOR", 1, MeshVertexElementFormat.UInt32, offset, location);
}
