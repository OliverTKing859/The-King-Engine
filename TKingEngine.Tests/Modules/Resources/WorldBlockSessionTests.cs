using TKingEngine.API.Module.Block;
using TKingEngine.API.Resources;
using TKingEngine.Modules.Resources;
using TKingEngine.Modules.Resources.Registry;
using Xunit;

namespace TKingEngine.Tests.Modules.Resources;

public class WorldBlockSessionTests
{
    private static readonly ResourceProvenance Source = new("test", "test");
    private static ResourceId Id(string value) => ResourceId.Parse(value);
    private static BlockDefinition Block(string id) => new(Id(id), true, true, false, "model", "full", "full", null);
    private static BlockRegistry Registry(params string[] blocks)
    {
        var registry = new BlockRegistry();
        registry.Register(new BlockDefinition(Id("game:air"), false, false, true, "none", "none", "none", null), Source);
        foreach (string block in blocks) registry.Register(Block(block), Source);
        Assert.True(registry.Finalize(Id("game:air")).Succeeded);
        return registry;
    }

    [Fact]
    public void MissingResourcesAndStatesRoundTripAndResolveAfterReinstall()
    {
        var original = new WorldBlockSession(Registry("a:other", "mod:one", "mod:two"));
        WorldPaletteEntry[] palette = [new(Id("game:air")), new(Id("mod:one"), "{\"variant\":42}"), new(Id("mod:two"))];
        var saved = original.CreateChunk(palette, new ushort[] { 1, 2, 1 }).Serialize();

        var withoutMod = new WorldBlockSession(Registry("z:unrelated"));
        var missing = withoutMod.LoadChunk(saved);
        Assert.True(missing.IsMissing(1));
        Assert.True(missing.IsMissing(2));
        Assert.NotEqual(missing.GetRuntimeId(0), missing.GetRuntimeId(1));
        Assert.True(withoutMod.TryGetMissing(missing.GetRuntimeId(0), out var missingId));
        Assert.Equal(Id("mod:one"), missingId);
        var anotherChunk = withoutMod.CreateChunk([new(Id("mod:two")), new(Id("mod:one"))], new ushort[] { 0, 1 });
        Assert.Equal(missing.GetRuntimeId(1), anotherChunk.GetRuntimeId(0));
        Assert.Equal(missing.GetRuntimeId(0), anotherChunk.GetRuntimeId(1));

        var reinstalled = new WorldBlockSession(Registry("mod:one", "mod:two"));
        var loaded = reinstalled.LoadChunk(missing.Serialize());
        Assert.False(loaded.IsMissing(1));
        Assert.Equal(Id("mod:one"), loaded.Palette[loaded.GetPaletteIndex(0)].Id);
        Assert.Equal("{\"variant\":42}", loaded.Palette[1].StateJson);
        Assert.NotEqual(missing.GetRuntimeId(0), loaded.GetRuntimeId(0));
    }

    [Fact]
    public void RejectsOutOfRangePaletteIndices()
    {
        var world = new WorldBlockSession(Registry());
        Assert.Throws<ArgumentException>(() => world.CreateChunk([new(Id("game:air"))], new ushort[] { 1 }));
    }
}
