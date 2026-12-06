using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Modules.Shader.HotReload;
using TKingEngine.Modules.Shader.Manager;
using TKingEngine.Modules.Shader.Program;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Variant;
using Xunit;

namespace TKingEngine.Test.Modules.Shader.HotReload;

public sealed class ShaderDefinitionRecompositionTests
{
    [Fact]
    public void ProgramDefinitionRegistry_ReplacesDefinitionAndMaintainsReverseLookup()
    {
        var registry = new ShaderProgramDefinitionRegistry();
        var first = new GraphicsShaderProgramDefinition(
            new ShaderProgramId("program:one"),
            new[] { new ShaderProgramArtifactReference(ShaderStage.Vertex, new ShaderArtifactId("artifact:one")) });
        var second = new GraphicsShaderProgramDefinition(
            first.Id,
            new[] { new ShaderProgramArtifactReference(ShaderStage.Vertex, new ShaderArtifactId("artifact:two")) });

        registry.Register(first);
        registry.Register(second);

        Assert.Empty(registry.FindByArtifact(new ShaderArtifactId("artifact:one")));
        Assert.Single(registry.FindByArtifact(new ShaderArtifactId("artifact:two")));
        Assert.Equal(new ShaderArtifactId("artifact:two"), registry.FindByArtifact(new ShaderArtifactId("artifact:two"))[0].Artifacts[0].Artifact);
    }

    [Fact]
    public void ProgramCandidate_RecompositionKeepsLastKnownGoodUntilActivation()
    {
        var artifacts = new ShaderRegistry(new ShaderManager());
        Publish(artifacts, "vertex:old", ShaderStage.Vertex, 1);
        Publish(artifacts, "fragment:old", ShaderStage.Fragment, 2);
        Publish(artifacts, "vertex:new", ShaderStage.Vertex, 3);
        Publish(artifacts, "fragment:new", ShaderStage.Fragment, 4);
        var state = new ShaderRuntimeStateStore();
        var definitions = new ShaderProgramDefinitionRegistry();
        var composer = new ShaderProgramComposer(artifacts, new ShaderProgramRegistry(), runtimeState: state, definitions: definitions);
        var oldDefinition = new GraphicsShaderProgramDefinition(new ShaderProgramId("program:reload"), new[]
        {
            new ShaderProgramArtifactReference(ShaderStage.Vertex, new ShaderArtifactId("vertex:old")),
            new ShaderProgramArtifactReference(ShaderStage.Fragment, new ShaderArtifactId("fragment:old"))
        });
        Assert.True(composer.Compose(oldDefinition).Succeeded);

        var newDefinition = new GraphicsShaderProgramDefinition(oldDefinition.Id, new[]
        {
            new ShaderProgramArtifactReference(ShaderStage.Vertex, new ShaderArtifactId("vertex:new")),
            new ShaderProgramArtifactReference(ShaderStage.Fragment, new ShaderArtifactId("fragment:new"))
        });
        Assert.True(composer.ComposeCandidate(newDefinition, 7).Succeeded);
        Assert.True(state.TryGetActiveProgram(oldDefinition.Id, out IShaderProgram activeBefore, out _));
        Assert.True(state.TryActivateProgramCandidate(oldDefinition.Id, 7));
        Assert.True(state.TryGetActiveProgram(oldDefinition.Id, out IShaderProgram activeAfter, out long generation));
        Assert.Equal(7, generation);
        Assert.NotEqual(activeBefore.CompositionFingerprint, activeAfter.CompositionFingerprint);
    }

    [Fact]
    public void VariantDefinitionRegistry_ResolvesByProgramAndArtifact()
    {
        var registry = new ShaderProgramVariantDefinitionRegistry();
        var definition = new ShaderProgramVariantDefinition(
            new ShaderProgramVariantId("program-variant:one"),
            new ShaderProgramId("program:one"),
            new[]
            {
                new ShaderProgramVariantAssignment(
                    ShaderStage.Vertex,
                    new ShaderVariantId("variant:vertex"),
                    new ShaderArtifactId("artifact:vertex"))
            });

        registry.Register(definition);

        Assert.Single(registry.FindByProgram(definition.Program));
        Assert.Single(registry.FindByArtifact(new ShaderArtifactId("artifact:vertex")));
        Assert.True(registry.Remove(definition.Id));
        Assert.Empty(registry.FindByProgram(definition.Program));
    }

    private static void Publish(ShaderRegistry registry, string id, ShaderStage stage, byte value)
        => registry.Publish(new ShaderArtifact(new ShaderArtifactId(id), null, stage, "main",
            new ShaderArtifactFormat("SPIR-V"), new[] { value }));
}
