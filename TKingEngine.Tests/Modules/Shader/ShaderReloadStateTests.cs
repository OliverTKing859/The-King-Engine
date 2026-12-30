using Xunit;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Dependencies;
using TKingEngine.Internal.Shader.Source.References;

using TKingEngine.Modules.Shader.HotReload;
using TKingEngine.Modules.Shader.Source;

namespace TKingEngine.Tests.Modules.Shader;

public sealed class ShaderReloadStateTests
{
    [Fact]
    public void DependencyIndex_FindsAllRootsAndReplacesOldSnapshot()
    {
        var index = new ShaderDependencyIndex();
        index.Update("shaders/a.vert", Graph("shaders/a.vert", "shared/common.glsl"));
        index.Update("shaders/b.vert", Graph("shaders/b.vert", "shared/common.glsl"));

        Assert.Equal(
            new[] { "shaders/a.vert", "shaders/b.vert" },
            index.FindAffectedRoots("shared/common.glsl")
            );

        index.Update("shaders/a.vert", Graph("shaders/a.vert", "shared/other.glsl"));

        Assert.Equal(new[] { "shaders/b.vert" }, index.FindAffectedRoots("shared/common.glsl"));
        Assert.Equal(new[] { "shaders/a.vert" }, index.FindAffectedRoots("shared/other.glsl"));
    }

    [Fact]
    public void GenerationStore_MakesOlderLeaseStaleAndCancelsIt()
    {
        using var store = new ShaderReloadGenerationStore();
        using ShaderReloadLease first = store.Begin("shaders/a.vert");
        using ShaderReloadLease second = store.Begin("shaders/a.vert");

        Assert.False(first.IsCurrent);
        Assert.True(first.CancellationToken.IsCancellationRequested);
        Assert.True(second.IsCurrent);
        Assert.Equal(2, second.Generation);
    }

    private static IShaderDependencyGraph Graph(string root, params string[] dependencies)
    {
        var graph = new ShaderDependencyGraph();
        var rootId = new ShaderSourceUnitId($"unit:{root}");
        graph.AddNode(new ShaderSourceDependencyNode(
            rootId,
            new ShaderSourceAssetId($"asset:{root}"),
            root,
            "GLSL",
            null,
            ShaderDependencyResolutionStatus.Resolved
            )
        );
        foreach (string dependency in dependencies)
        {
            var dependencyId = new ShaderSourceUnitId($"unit:{dependency}");
            graph.AddNode(new ShaderSourceDependencyNode(
                dependencyId,
                new ShaderSourceAssetId($"asset:{dependency}"),
                dependency,
                "GLSL",
                null,
                ShaderDependencyResolutionStatus.Resolved
                )
            );
            graph.AddEdge(new ShaderSourceDependencyEdge(
                rootId,
                dependencyId,
                new ShaderSourceReference(dependency, ShaderSourceReferenceKind.Include),
                null,
                null,
                ShaderDependencyResolutionStatus.Resolved
                )
            );
        }

        return graph;
    }
}
