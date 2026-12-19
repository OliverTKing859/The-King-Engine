using TKingEngine.API.Module.Block;
using TKingEngine.API.Module.Model;
using TKingEngine.API.Resources;
using TKingEngine.Modules.Assets.Facade;
using TKingEngine.Modules.Resources;
using Xunit;

namespace TKingEngine.Tests.Modules.Resources;

public class ContentRegistryTests
{
    private static readonly ResourceProvenance Source = new("game", "test.json");
    private const string Air = """{"schemaVersion":1,"id":"game:air","properties":{"solid":false,"opaque":false,"replaceable":true,"render":"none","collision":"none","occlusion":"none"}}""";
    private const string Material = """{"schemaVersion":1,"id":"game:mat","renderLayer":"opaque","textures":{"albedo":"game:texture/stone"}}""";
    private const string Block = """{"schemaVersion":1,"id":"game:stone","properties":{"solid":true,"opaque":true,"replaceable":false,"render":"model","collision":"full","occlusion":"full"},"model":"game:cube","materials":{"all":"game:mat"}}""";
    private const string Cube = """{"schemaVersion":1,"id":"game:cube","geometry":"cube","faces":{"up":{"materialSlot":"all","uv":[0,0,1,1]},"down":{"materialSlot":"all","uv":[0,0,1,1]},"north":{"materialSlot":"all","uv":[0,0,1,1]},"south":{"materialSlot":"all","uv":[0,0,1,1]},"east":{"materialSlot":"all","uv":[0,0,1,1]},"west":{"materialSlot":"all","uv":[0,0,1,1]}}}""";

    [Fact]
    public void ParsesAndFinalizesDefinitionsBeforeAssigningIds()
    {
        IContentRegistry content = new ContentRegistryFacade(new ContentRegistry());
        Assert.True(content.RegisterBlockJson(Air, Source).Succeeded);
        Assert.True(content.RegisterBlockJson(Block, Source).Succeeded);
        Assert.True(content.RegisterMaterialJson(Material, Source).Succeeded);
        Assert.True(content.RegisterModelJson(Cube, Source).Succeeded);
        Assert.False(content.Blocks.TryGetRuntimeId(ResourceId.Parse("game:stone"), out _));
        Assert.True(content.Finalize(ResourceId.Parse("game:air")).Succeeded);
        Assert.True(content.Blocks.TryGetRuntimeId(ResourceId.Parse("game:air"), out var air));
        Assert.Equal(BlockRuntimeId.Air, air);
        Assert.True(content.TryGetResolvedModel(ResourceId.Parse("game:cube"), out var model));
        Assert.Equal("all", model.Faces[ModelFace.Up].MaterialSlot);
        Assert.Equal("registry.frozen", content.RegisterBlockJson(Air, Source).Diagnostic!.Code);
    }

    [Fact]
    public void InvalidJsonAndMissingReferencesAreDiagnosed()
    {
        IContentRegistry content = new ContentRegistryFacade(new ContentRegistry());
        Assert.Equal("content.invalid", content.RegisterBlockJson("{", Source).Diagnostic!.Code);
        content.RegisterBlockJson(Air, Source);
        content.RegisterBlockJson(Block, Source);
        Assert.Equal("block.model_missing", content.Finalize(ResourceId.Parse("game:air")).Diagnostic!.Code);
        Assert.False(content.Blocks.IsFrozen);
    }

    [Fact]
    public void TextureResourcesHaveTypedIdsAndRequireSafeMountedPaths()
    {
        IContentRegistry content = new ContentRegistryFacade(new ContentRegistry());
        const string json = """{"schemaVersion":1,"id":"game:texture/stone","asset":"game://textures/stone.png"}""";
        Assert.True(content.RegisterTextureJson(json, Source).Succeeded);
        Assert.True(content.Textures.TryGet(ResourceId.Parse("GAME:texture/stone"), out var texture));
        Assert.Equal("game://textures/stone.png", texture.AssetPath);
        Assert.Equal("registry.duplicate", content.RegisterTextureJson(json, Source).Diagnostic!.Code);
        Assert.Equal("content.invalid", content.RegisterTextureJson("""{"schemaVersion":1,"id":"game:x","asset":"game://../x.png"}""", Source).Diagnostic!.Code);
    }

    [Fact]
    public void CustomResourceTypesUseTheSameProvenanceAndFreezeLifecycle()
    {
        IContentRegistry content = new ContentRegistryFacade(new ContentRegistry());
        var id = ResourceId.Parse("game:custom");
        var definition = new CustomDefinition("payload");

        Assert.True(content.RegisterCustom(id, definition, Source).Succeeded);
        Assert.Equal("registry.duplicate", content.RegisterCustom(id, definition, Source).Diagnostic!.Code);
        Assert.True(content.RegisterBlockJson(Air, Source).Succeeded);
        Assert.True(content.Finalize(ResourceId.Parse("game:air")).Succeeded);

        IReadOnlyResourceRegistry<CustomDefinition> registry = content.GetCustomResources<CustomDefinition>();
        Assert.True(registry.IsFrozen);
        Assert.True(registry.TryGet(id, out CustomDefinition actual));
        Assert.Same(definition, actual);
        Assert.Equal(Source, Assert.IsType<ResourceProvenance>(GetProvenance(registry, id)));
        Assert.Equal("registry.frozen", content.RegisterCustom(ResourceId.Parse("game:later"), definition, Source).Diagnostic!.Code);
    }

    private static ResourceProvenance? GetProvenance<T>(IReadOnlyResourceRegistry<T> registry, ResourceId id) where T : class
        => registry.TryGetProvenance(id, out ResourceProvenance provenance) ? provenance : null;

    private sealed record CustomDefinition(string Value);
}
