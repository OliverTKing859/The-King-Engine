using TKingEngine.API.Module.Block;
using TKingEngine.API.Resources;
using TKingEngine.Modules.Resources.Registry;
using Xunit;

namespace TKingEngine.Tests.Modules.Resources;

public class BlockRegistryTests
{
    private static BlockDefinition Air => new(ResourceId.Parse("game:air"), false, false, true, "none", "none", "none", null);
    private static BlockDefinition Stone => new(ResourceId.Parse("game:stone"), true, true, false, "model", "full", "full", null);
    private static readonly ResourceProvenance Source = new("game", "test");

    [Fact]
    public void FinalizationAssignsAirZeroAndProvidesBothLookups()
    {
        var registry = new BlockRegistry();
        Assert.True(registry.Register(Stone, Source).Succeeded);
        Assert.True(registry.Register(Air, Source).Succeeded);
        Assert.True(registry.Finalize(Air.Id).Succeeded);
        Assert.True(registry.TryGetRuntimeId(Air.Id, out var air));
        Assert.Equal(BlockRuntimeId.Air, air);
        Assert.True(registry.TryGetRuntimeId(Stone.Id, out var stone));
        Assert.NotEqual(air, stone);
        Assert.True(registry.TryGet(stone, out var found));
        Assert.Equal(Stone.Id, found.Id);
        Assert.Equal("registry.frozen", registry.Register(Stone, Source).Diagnostic!.Code);
    }

    [Fact]
    public void CapacityAndMissingAirFailWithoutFreezing()
    {
        var registry = new BlockRegistry(capacity: 1);
        registry.Register(Stone, Source);
        Assert.Equal("block.air_missing", registry.Finalize(Air.Id).Diagnostic!.Code);
        registry.Register(Air, Source);
        Assert.Equal("block.capacity", registry.Finalize(Air.Id).Diagnostic!.Code);
        Assert.False(registry.IsFrozen);
    }
}
