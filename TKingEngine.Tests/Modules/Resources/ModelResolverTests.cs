using TKingEngine.API.Module.Model;
using TKingEngine.API.Resources;
using TKingEngine.Modules.Resources.Model;
using TKingEngine.Modules.Resources.Registry;
using Xunit;

namespace TKingEngine.Tests.Modules.Resources;

public class ModelResolverTests
{
    private static readonly ResourceProvenance Source = new("test", "test.json");
    private static ResourceId Id(string path) => ResourceId.Parse("test:" + path);

    [Fact]
    public void ResolvesInheritedFacesAndChildOverrides()
    {
        var registry = new ResourceRegistry<ModelDefinition>();
        var faces = Enum.GetValues<ModelFace>().ToDictionary(f => f, _ => new ModelFaceDefinition("all", 0, 0, 1, 1));
        registry.Register(Id("cube"), new(Id("cube"), null, "cube", faces), Source);
        registry.Register(Id("grass"), new(Id("grass"), Id("cube"), null,
            new Dictionary<ModelFace, ModelFaceDefinition> { [ModelFace.Up] = new("top", 0, 0, 1, 1) }), Source);
        var resolver = new ModelResolver(registry);
        Assert.True(resolver.TryResolve(Id("grass"), out var model, out _));
        Assert.Equal("top", model.Faces[ModelFace.Up].MaterialSlot);
        Assert.Equal("all", model.Faces[ModelFace.Down].MaterialSlot);
    }

    [Fact]
    public void ReportsMissingParentsAndCycles()
    {
        var registry = new ResourceRegistry<ModelDefinition>();
        registry.Register(Id("missing"), new(Id("missing"), Id("absent"), null, new Dictionary<ModelFace, ModelFaceDefinition>()), Source);
        registry.Register(Id("a"), new(Id("a"), Id("b"), null, new Dictionary<ModelFace, ModelFaceDefinition>()), Source);
        registry.Register(Id("b"), new(Id("b"), Id("a"), null, new Dictionary<ModelFace, ModelFaceDefinition>()), Source);
        var resolver = new ModelResolver(registry);
        Assert.False(resolver.TryResolve(Id("missing"), out _, out var missing));
        Assert.Equal("model.missing", missing!.Code);
        Assert.False(resolver.TryResolve(Id("a"), out _, out var cycle));
        Assert.Equal("model.cycle", cycle!.Code);
    }
}
