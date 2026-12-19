using TKingEngine.API.Resources;
using TKingEngine.Modules.Resources.Registry;
using Xunit;

namespace TKingEngine.Tests.Modules.Resources;

public class ResourceRegistryTests
{
    [Fact]
    public void ResourceIdsAreCanonicalAndHashEqually()
    {
        var a = ResourceId.Parse("CreateYourAdventure:Model/Block/Stone");
        var b = new ResourceId("createyouradventure", "model/block/stone");
        Assert.Equal(b, a);
        Assert.Equal(b.GetHashCode(), a.GetHashCode());
        Assert.Equal("createyouradventure:model/block/stone", a.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("stone")]
    [InlineData(":stone")]
    [InlineData("x:")]
    [InlineData("x:a/../b")]
    [InlineData("x:a/./b")]
    [InlineData("x:a//b")]
    [InlineData("x:a\\b")]
    [InlineData("x:y:z")]
    public void RejectsInvalidIds(string text) => Assert.False(ResourceId.TryParse(text, out _));

    [Fact]
    public void DuplicatesAndFrozenWritesAreRejected()
    {
        var registry = new ResourceRegistry<string>();
        var id = ResourceId.Parse("test:stone");
        var source = new ResourceProvenance("test", "stone.json");
        Assert.True(registry.Register(id, "original", source).Succeeded);
        Assert.Equal("registry.duplicate", registry.Register(id, "replacement", source).Diagnostic!.Code);
        registry.Freeze();
        Assert.Equal("registry.frozen", registry.Register(ResourceId.Parse("test:dirt"), "dirt", source).Diagnostic!.Code);
        Assert.True(registry.TryGet(id, out var value));
        Assert.Equal("original", value);
    }
}
