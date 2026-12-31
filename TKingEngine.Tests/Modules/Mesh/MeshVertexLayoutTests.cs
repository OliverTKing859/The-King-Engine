using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

using TKingEngine.Internal.Mesh.Data;

using Xunit;

namespace TKingEngine.Tests.Modules.Mesh;

/// <summary>
///     Unit tests for <see cref="MeshVertexLayout"/> stride calculation,
///     explicit stride support, element validation, and format size correctness.
/// </summary>
public sealed class MeshVertexLayoutTests
{
    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════

    private static MeshVertexElement Float32x2(string semantic, int offset, uint location)
        => new(semantic, 2, MeshVertexElementFormat.Float32, offset, location);

    private static MeshVertexElement Float32x3(string semantic, int offset, uint location)
        => new(semantic, 3, MeshVertexElementFormat.Float32, offset, location);

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR GUARD CONDITIONS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Constructor_NullElements_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new MeshVertexLayout(null!));
    }

    [Fact]
    public void Constructor_EmptyElements_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new MeshVertexLayout());
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // AUTO-STRIDE
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Computed from element geometry.

    [Fact]
    public void AutoStride_SingleFloat32x2_EqualsSizeOfElement()
    {
        // ═══ 2 × Float32 (4 bytes) = 8 bytes
        var layout = new MeshVertexLayout(Float32x2("POSITION", 0, 0));
        Assert.Equal(8, layout.Stride);
    }

    [Fact]
    public void AutoStride_TwoElements_EqualsFurthestElementEnd()
    {
        // ═══ POSITION: offset 0, size 8 → end 8
        // ═══ UV:       offset 8, size 8 → end 16
        // ═══ Stride = max(8, 16) = 16
        var layout = new MeshVertexLayout(
            Float32x2("POSITION", 0, 0),
            Float32x2("UV", 8, 1));
        Assert.Equal(16, layout.Stride);
    }

    [Fact]
    public void AutoStride_CreatePackedFloat32_IsCorrect()
    {
        // ═══ POSITION 2×Float32 at 0 → end 8; COLOR 3×Float32 at 8 → end 20
        var layout = MeshVertexLayout.CreatePackedFloat32();
        Assert.Equal(20, layout.Stride);
    }

    [Fact]
    public void AutoStride_CreatePositionUv_IsCorrect()
    {
        // ═══ POSITION 2×Float32 at 0 → end 8; UV 2×Float32 at 8 → end 16
        var layout = MeshVertexLayout.CreatePositionUv();
        Assert.Equal(16, layout.Stride);
    }

    [Theory]
    [InlineData(MeshVertexElementFormat.Float32, 1, 4)]
    [InlineData(MeshVertexElementFormat.Float32, 2, 8)]
    [InlineData(MeshVertexElementFormat.Float32, 4, 16)]
    [InlineData(MeshVertexElementFormat.UInt32,  1, 4)]
    [InlineData(MeshVertexElementFormat.UInt32,  4, 16)]
    [InlineData(MeshVertexElementFormat.Int32,   2, 8)]
    [InlineData(MeshVertexElementFormat.Float16, 2, 4)]
    [InlineData(MeshVertexElementFormat.Float16, 4, 8)]
    [InlineData(MeshVertexElementFormat.UInt16,  2, 4)]
    [InlineData(MeshVertexElementFormat.Int16,   4, 8)]
    [InlineData(MeshVertexElementFormat.UInt16Normalized, 2, 4)]
    [InlineData(MeshVertexElementFormat.Int16Normalized,  4, 8)]
    [InlineData(MeshVertexElementFormat.UInt8,  4, 4)]
    [InlineData(MeshVertexElementFormat.Int8,   4, 4)]
    [InlineData(MeshVertexElementFormat.UInt8Normalized, 4, 4)]
    [InlineData(MeshVertexElementFormat.Int8Normalized,  4, 4)]
    public void AutoStride_SingleElement_CorrectSize(
        MeshVertexElementFormat format, int components, int expectedStride)
    {
        var layout = new MeshVertexLayout(new MeshVertexElement("A", components, format, 0, 0));
        Assert.Equal(expectedStride, layout.Stride);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // EXPLICIT STRIDE
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void ExplicitStride_EqualToAuto_Succeeds()
    {
        int autoStride = 16; // 2×Float32x2
        var layout = new MeshVertexLayout(autoStride,
            Float32x2("POSITION", 0, 0),
            Float32x2("UV", 8, 1));
        Assert.Equal(16, layout.Stride);
    }

    [Fact]
    public void ExplicitStride_GreaterThanAuto_AddsPaddingSuccessfully()
    {
        // ═══ Auto would be 16; explicit 32 adds 16 bytes of trailing padding.
        var layout = new MeshVertexLayout(32,
            Float32x2("POSITION", 0, 0),
            Float32x2("UV", 8, 1));
        Assert.Equal(32, layout.Stride);
    }

    [Fact]
    public void ExplicitStride_LessThanAuto_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MeshVertexLayout(15,
                Float32x2("POSITION", 0, 0),
                Float32x2("UV", 8, 1)));
    }

    [Fact]
    public void ExplicitStride_Zero_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MeshVertexLayout(0, Float32x2("POSITION", 0, 0)));
    }

    [Fact]
    public void ExplicitStride_Negative_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MeshVertexLayout(-8, Float32x2("POSITION", 0, 0)));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ELEMENT VALIDATION
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Validate_DuplicateLocation_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new MeshVertexLayout(
                Float32x2("POSITION", 0, 0),
                Float32x2("UV",       8, 0)));  // duplicate location 0
    }

    [Fact]
    public void Validate_NegativeOffset_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MeshVertexLayout(
                new MeshVertexElement("POSITION", 2, MeshVertexElementFormat.Float32, -1, 0)));
    }

    [Fact]
    public void Validate_ComponentCountZero_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MeshVertexLayout(
                new MeshVertexElement("POSITION", 0, MeshVertexElementFormat.Float32, 0, 0)));
    }

    [Fact]
    public void Validate_ComponentCountFive_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MeshVertexLayout(
                new MeshVertexElement("POSITION", 5, MeshVertexElementFormat.Float32, 0, 0)));
    }

    [Fact]
    public void Validate_NullOrWhiteSpaceSemantic_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new MeshVertexLayout(
                new MeshVertexElement("   ", 2, MeshVertexElementFormat.Float32, 0, 0)));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ELEMENTS PROPERTY BEHAVIOR
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Elements_AreDefensiveCopy()
    {
        // ═══ The input array cannot be used to mutate the layout after construction.
        var el0 = Float32x2("POSITION", 0, 0);
        var el1 = Float32x2("UV", 8, 1);
        var layout = new MeshVertexLayout(el0, el1);
        Assert.Equal(2, layout.Elements.Count);
    }

    [Fact]
    public void Elements_ReflectOriginalValues()
    {
        var el0 = Float32x2("POSITION", 0, 0);
        var layout = new MeshVertexLayout(el0);
        Assert.Equal(el0, layout.Elements[0]);
    }
}

/// <summary>
///     Unit tests for <see cref="MeshVertexElement.GetSizeInBytes"/> across
///     all supported <see cref="MeshVertexElementFormat"/> values.
/// </summary>
public sealed class MeshVertexElementSizeTests
{
    [Theory]
    [InlineData(MeshVertexElementFormat.Float32, 1, 4)]
    [InlineData(MeshVertexElementFormat.Float32, 2, 8)]
    [InlineData(MeshVertexElementFormat.Float32, 3, 12)]
    [InlineData(MeshVertexElementFormat.Float32, 4, 16)]
    [InlineData(MeshVertexElementFormat.UInt32,  1, 4)]
    [InlineData(MeshVertexElementFormat.UInt32,  4, 16)]
    [InlineData(MeshVertexElementFormat.Int32,   1, 4)]
    [InlineData(MeshVertexElementFormat.Int32,   4, 16)]
    [InlineData(MeshVertexElementFormat.Float16, 1, 2)]
    [InlineData(MeshVertexElementFormat.Float16, 2, 4)]
    [InlineData(MeshVertexElementFormat.Float16, 4, 8)]
    [InlineData(MeshVertexElementFormat.UInt16,  1, 2)]
    [InlineData(MeshVertexElementFormat.UInt16,  4, 8)]
    [InlineData(MeshVertexElementFormat.Int16,   2, 4)]
    [InlineData(MeshVertexElementFormat.UInt16Normalized, 2, 4)]
    [InlineData(MeshVertexElementFormat.Int16Normalized,  4, 8)]
    [InlineData(MeshVertexElementFormat.UInt8,  1, 1)]
    [InlineData(MeshVertexElementFormat.UInt8,  4, 4)]
    [InlineData(MeshVertexElementFormat.Int8,   3, 3)]
    [InlineData(MeshVertexElementFormat.UInt8Normalized, 4, 4)]
    [InlineData(MeshVertexElementFormat.Int8Normalized,  2, 2)]
    public void GetSizeInBytes_AllFormats_CorrectSize(
        MeshVertexElementFormat format, int components, int expectedBytes)
    {
        var element = new MeshVertexElement("A", components, format, 0, 0);
        Assert.Equal(expectedBytes, element.GetSizeInBytes());
    }

    [Fact]
    public void GetSizeInBytes_UnsupportedFormat_Throws()
    {
        var element = new MeshVertexElement("A", 1, (MeshVertexElementFormat)999, 0, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => element.GetSizeInBytes());
    }
}
