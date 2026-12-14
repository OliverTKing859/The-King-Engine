using AssetPathParser = TKingEngine.Composition.Modules.Contracts.Assets.AssetPathParser;
using Xunit;

namespace TKingEngine.Test.Modules.Assets;

public sealed class AssetPathParserTests
{
    // ════════════════════════════════════════════════════════════════════════════════
    // LEGACY PATHS
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void Parse_LegacyRelativePath_ReturnsMountIdNull()
    {
        var (mountId, relativePath) = AssetPathParser.Parse("shaders/cube/cube.vert");

        Assert.Null(mountId);
        Assert.Equal("shaders/cube/cube.vert", relativePath);
    }

    [Fact]
    public void Parse_LegacyPathWithBackslashes_NormalisesToForwardSlashes()
    {
        var (mountId, relativePath) = AssetPathParser.Parse(@"shaders\cube\cube.vert");

        Assert.Null(mountId);
        Assert.Equal("shaders/cube/cube.vert", relativePath);
    }

    [Fact]
    public void Parse_LegacyPathWithLeadingSlash_StripsLeadingSlash()
    {
        var (mountId, relativePath) = AssetPathParser.Parse("/shaders/cube/cube.vert");

        Assert.Null(mountId);
        Assert.Equal("shaders/cube/cube.vert", relativePath);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // MOUNTED PATHS
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void Parse_EngineMountedPath_ReturnsMountIdAndRelativePath()
    {
        var (mountId, relativePath) = AssetPathParser.Parse("engine://shaders/imgui/imgui.vert");

        Assert.Equal("engine", mountId);
        Assert.Equal("shaders/imgui/imgui.vert", relativePath);
    }

    [Fact]
    public void Parse_GameMountedPath_ReturnsMountIdAndRelativePath()
    {
        var (mountId, relativePath) = AssetPathParser.Parse("game://textures/blocks/dirt.png");

        Assert.Equal("game", mountId);
        Assert.Equal("textures/blocks/dirt.png", relativePath);
    }

    [Fact]
    public void Parse_MountedPathWithBackslashes_NormalisesToForwardSlashes()
    {
        var (mountId, relativePath) = AssetPathParser.Parse(@"engine://shaders\imgui\imgui.vert");

        Assert.Equal("engine", mountId);
        Assert.Equal("shaders/imgui/imgui.vert", relativePath);
    }

    [Fact]
    public void Parse_MountedPathWithLeadingSlashAfterSeparator_StripsLeadingSlash()
    {
        var (mountId, relativePath) = AssetPathParser.Parse("engine:///shaders/imgui/imgui.vert");

        Assert.Equal("engine", mountId);
        Assert.Equal("shaders/imgui/imgui.vert", relativePath);
    }

    [Fact]
    public void Parse_MountedPathWithHyphenInMountId_Succeeds()
    {
        var (mountId, relativePath) = AssetPathParser.Parse("my-mount://shaders/foo.vert");

        Assert.Equal("my-mount", mountId);
        Assert.Equal("shaders/foo.vert", relativePath);
    }

    [Fact]
    public void Parse_MountedPathWithUnderscoreInMountId_Succeeds()
    {
        var (mountId, relativePath) = AssetPathParser.Parse("my_mount://shaders/foo.vert");

        Assert.Equal("my_mount", mountId);
        Assert.Equal("shaders/foo.vert", relativePath);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CACHE KEYS
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void ToCacheKey_EngineMountedPath_ContainsMountPrefix()
    {
        string key = AssetPathParser.ToCacheKey("engine", "shaders/foo.vert");

        Assert.Equal("engine://shaders/foo.vert", key);
    }

    [Fact]
    public void ToCacheKey_GameMountedPath_ContainsMountPrefix()
    {
        string key = AssetPathParser.ToCacheKey("game", "shaders/foo.vert");

        Assert.Equal("game://shaders/foo.vert", key);
    }

    [Fact]
    public void ToCacheKey_LegacyPath_DoesNotContainPrefix()
    {
        string key = AssetPathParser.ToCacheKey(null, "shaders/foo.vert");

        Assert.Equal("shaders/foo.vert", key);
        Assert.DoesNotContain("://", key);
    }

    [Fact]
    public void ToCacheKey_EngineMountVsGameMount_ProduceDistinctKeys()
    {
        string engineKey = AssetPathParser.ToCacheKey("engine", "shaders/shared.vert");
        string gameKey   = AssetPathParser.ToCacheKey("game",   "shaders/shared.vert");
        string legacyKey = AssetPathParser.ToCacheKey(null,     "shaders/shared.vert");

        Assert.NotEqual(engineKey, gameKey);
        Assert.NotEqual(engineKey, legacyKey);
        Assert.NotEqual(gameKey,   legacyKey);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // DIRECTORY TRAVERSAL REJECTION
    // ════════════════════════════════════════════════════════════════════════════════
    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("shaders/../../../etc/passwd")]
    [InlineData("shaders/..")]
    [InlineData("../shaders/foo.vert")]
    public void Parse_LegacyPathWithTraversal_Throws(string path)
    {
        Assert.Throws<ArgumentException>(() => AssetPathParser.Parse(path));
    }

    [Theory]
    [InlineData("engine://../../etc/passwd")]
    [InlineData("engine://shaders/../../../etc/passwd")]
    [InlineData("engine://shaders/..")]
    [InlineData("game://../shaders/foo.vert")]
    public void Parse_MountedPathWithTraversal_Throws(string path)
    {
        Assert.Throws<ArgumentException>(() => AssetPathParser.Parse(path));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // COLON IN RELATIVE COMPONENT REJECTION
    // ════════════════════════════════════════════════════════════════════════════════
    [Theory]
    [InlineData("C:/Windows/System32")]
    [InlineData("shaders/C:/foo.vert")]
    public void Parse_LegacyPathWithColonInRelative_Throws(string path)
    {
        Assert.Throws<ArgumentException>(() => AssetPathParser.Parse(path));
    }

    [Theory]
    [InlineData("engine://C:/Windows/System32")]
    [InlineData("engine://shaders/C:/foo.vert")]
    public void Parse_MountedPathWithColonInRelative_Throws(string path)
    {
        Assert.Throws<ArgumentException>(() => AssetPathParser.Parse(path));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // EMPTY / NULL INPUT REJECTION
    // ════════════════════════════════════════════════════════════════════════════════
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyOrNullPath_Throws(string? path)
    {
        Assert.ThrowsAny<ArgumentException>(() => AssetPathParser.Parse(path!));
    }

    [Fact]
    public void Parse_MountedPathWithEmptyRelativeComponent_Throws()
    {
        Assert.Throws<ArgumentException>(() => AssetPathParser.Parse("engine://"));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // INVALID MOUNT IDENTIFIER REJECTION
    // ════════════════════════════════════════════════════════════════════════════════
    [Theory]
    [InlineData("en gine://shaders/foo.vert")]  // space in mount id
    [InlineData(".engine://shaders/foo.vert")]   // dot in mount id
    [InlineData("en/gine://shaders/foo.vert")]   // slash in mount id
    public void Parse_MountedPathWithInvalidMountId_Throws(string path)
    {
        Assert.Throws<ArgumentException>(() => AssetPathParser.Parse(path));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // NORMALISATION CONSISTENCY
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void Parse_SamePathWithDifferentSeparators_ProduceSameCacheKey()
    {
        var (m1, r1) = AssetPathParser.Parse("shaders/cube/cube.vert");
        var (m2, r2) = AssetPathParser.Parse(@"shaders\cube\cube.vert");

        Assert.Equal(AssetPathParser.ToCacheKey(m1, r1), AssetPathParser.ToCacheKey(m2, r2));
    }

    [Fact]
    public void Parse_SameMountedPathWithDifferentSeparators_ProduceSameCacheKey()
    {
        var (m1, r1) = AssetPathParser.Parse("engine://shaders/imgui/imgui.vert");
        var (m2, r2) = AssetPathParser.Parse(@"engine://shaders\imgui\imgui.vert");

        Assert.Equal(AssetPathParser.ToCacheKey(m1, r1), AssetPathParser.ToCacheKey(m2, r2));
    }
}
