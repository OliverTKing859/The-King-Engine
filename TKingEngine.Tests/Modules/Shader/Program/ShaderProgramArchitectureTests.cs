using Xunit;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Manager;
using TKingEngine.Modules.Shader.Program;
using TKingEngine.Modules.Shader.Registry;

namespace TKingEngine.Tests.Modules.Shader.Program;

public sealed class ShaderProgramArchitectureTests
{
    [Fact]
    public void GraphicsProgram_ComposesRequiredAndOptionalStages()
    {
        var artifacts = CreateArtifacts(
            (ShaderStage.Vertex, "vertex"),
            (ShaderStage.Fragment, "fragment"),
            (ShaderStage.Geometry, "geometry")
            );
        var composer = CreateComposer(artifacts.Registry, out _);
        var definition = new GraphicsShaderProgramArtifactDefinition(
            new ShaderProgramDomainId("program:graphics"),
            artifacts.Artifacts.Select(static item => new ShaderProgramArtifactReference(item.Stage, item.Id))
            );

        ShaderProgramCompositionResult result = composer.Compose(definition);

        Assert.True(result.Succeeded);
        Assert.IsType<GraphicsShaderProgram>(result.Program);
        Assert.Equal(3, result.Program!.Artifacts.Count);
        Assert.Equal(ShaderProgramState.Valid, result.Program.State);
        Assert.False(string.IsNullOrWhiteSpace(result.Program.CompositionFingerprint));
    }

    [Fact]
    public void GraphicsProgram_RejectsIncompleteTessellationAndComputeStages()
    {
        var artifacts = CreateArtifacts(
            (ShaderStage.Vertex, "vertex"),
            (ShaderStage.Fragment, "fragment"),
            (ShaderStage.TessellationControl, "control"),
            (ShaderStage.Compute, "compute")
            );
        var composer = CreateComposer(artifacts.Registry, out _);
        var definition = new GraphicsShaderProgramArtifactDefinition(
            new ShaderProgramDomainId("program:invalid-graphics"),
            artifacts.Artifacts.Select(static item => new ShaderProgramArtifactReference(item.Stage, item.Id))
            );

        ShaderProgramCompositionResult result = composer.Compose(definition);

        Assert.False(result.Succeeded);
        Assert.Null(result.Program);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "ComputeStageInGraphicsProgram");
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "IncompleteTessellation");
    }

    [Fact]
    public void ComputeProgram_RequiresExactlyOneComputeArtifact()
    {
        var artifacts = CreateArtifacts((ShaderStage.Compute, "compute"), (ShaderStage.Vertex, "vertex"));
        var composer = CreateComposer(artifacts.Registry, out _);
        var definition = new ComputeShaderProgramArtifactDefinition(
            new ShaderProgramDomainId("program:compute"),
            artifacts.Artifacts.Select(static item => new ShaderProgramArtifactReference(item.Stage, item.Id))
            );

        ShaderProgramCompositionResult result = composer.Compose(definition);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "InvalidComputeComposition");
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "GraphicsStageInComputeProgram");
    }

    [Fact]
    public void CompositionFingerprint_IsIndependentFromLogicalProgramId()
    {
        var artifacts = CreateArtifacts((ShaderStage.Vertex, "vertex"), (ShaderStage.Fragment, "fragment"));
        var composer = CreateComposer(artifacts.Registry, out _);
        var references = artifacts.Artifacts
            .Select(static item => new ShaderProgramArtifactReference(item.Stage, item.Id))
            .ToArray();

        ShaderProgramCompositionResult first = composer.Compose(new GraphicsShaderProgramArtifactDefinition(
            new ShaderProgramDomainId("program:first"), references
            )
        );
        ShaderProgramCompositionResult second = composer.Compose(new GraphicsShaderProgramArtifactDefinition(
            new ShaderProgramDomainId("program:second"), references
            )
        );

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        Assert.NotEqual(first.Program!.Id, second.Program!.Id);
        Assert.Equal(first.Program.CompositionFingerprint, second.Program.CompositionFingerprint);
    }

    [Fact]
    public void InvalidComposition_IsNotPublished()
    {
        var artifacts = CreateArtifacts((ShaderStage.Vertex, "vertex"));
        var programRegistry = new ShaderProgramRegistry();
        var composer = new ShaderProgramComposer(artifacts.Registry, programRegistry);
        var definition = new GraphicsShaderProgramArtifactDefinition(
            new ShaderProgramDomainId("program:missing-fragment"),
            new[] { new ShaderProgramArtifactReference(ShaderStage.Vertex, artifacts.Artifacts[0].Id) }
            );

        ShaderProgramCompositionResult result = composer.Compose(definition);

        Assert.False(result.Succeeded);
        Assert.False(programRegistry.TryGet(definition.Id, out _));
    }

    private static ShaderProgramComposer CreateComposer(
        ShaderRegistry            registry,
        out ShaderProgramRegistry programs
        )
    {
        programs = new ShaderProgramRegistry();

        return new ShaderProgramComposer(registry, programs);
    }

    private static (ShaderRegistry Registry, List<(ShaderStage Stage, ShaderArtifactId Id)> Artifacts)
        CreateArtifacts(params (ShaderStage Stage, string Name)[] stages)
    {
        var registry = new ShaderRegistry(new ShaderManager());
        var result = new List<(ShaderStage, ShaderArtifactId)>();
        foreach ((ShaderStage stage, string name) in stages)
        {
            var artifact = new ShaderArtifact(
                new ShaderArtifactId($"artifact:{name}"), null, stage, "main",
                new ShaderArtifactFormat("SPIR-V"), new byte[] { 1, 2, 3 }
                );
            registry.Publish(artifact);
            result.Add((stage, artifact.Id));
        }

        return (registry, result);
    }
}
