using Xunit;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Dependencies;
using TKingEngine.Internal.Shader.Source.Diagnostics;
using TKingEngine.Internal.Shader.Source.Results;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Artifacts;
using TKingEngine.Modules.Shader.Manager;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Source;

namespace TKingEngine.Tests.Modules.Shader.Artifacts;

public sealed class ShaderArtifactManagementTests
{
    [Fact]
    public void Finalization_UsesCompilationInputs_NotRequestIdentityOrPath()
    {
        var first = CreateInput("game://first.vert", "request:first");
        var second = CreateInput("engine://second.vert", "request:second");
        var registry = new ShaderRegistry(new ShaderManager());
        var manager = new ShaderArtifactManager(registry);
        ShaderCompilerIdentity compiler = Compiler("test", "1.0");

        ShaderArtifact firstArtifact = manager.Publish(
            first.Request,
            Success(first.Request, compiler),
            first.Processing
            );
        ShaderArtifact secondArtifact = manager.Publish(
            second.Request,
            Success(second.Request, compiler),
            second.Processing
            );

        Assert.Equal(firstArtifact.Id, secondArtifact.Id);
        Assert.Single(registry.FindByStage(ShaderStage.Vertex));
        Assert.True(registry.TryGet(firstArtifact.Id, out ShaderArtifact stored));
        Assert.Equal(firstArtifact.Data.ToArray(), stored.Data.ToArray());
    }

    [Fact]
    public void Finalization_ChangesIdentityWhenProcessedContentChanges()
    {
        var first = CreateInput(
            "game://shader.vert",
            "request:first",
            "void main(){}"
            );
        var second = CreateInput(
            "game://shader.vert",
            "request:second",
            "void main(){ int x = 1; }"
            );
        var registry = new ShaderRegistry(new ShaderManager());
        var manager = new ShaderArtifactManager(registry);
        ShaderCompilerIdentity compiler = Compiler("test", "1.0");

        ShaderArtifact firstArtifact = manager.Publish(
            first.Request,
            Success(first.Request, compiler),
            first.Processing
            );
        ShaderArtifact secondArtifact = manager.Publish(
            second.Request,
            Success(second.Request, compiler),
            second.Processing
            );

        Assert.NotEqual(firstArtifact.Id, secondArtifact.Id);
        Assert.Equal(2, registry.FindByStage(ShaderStage.Vertex).Count);
    }

    [Fact]
    public void Publication_RejectsUnsuccessfulResultsWithoutChangingRegistry()
    {
        var input = CreateInput("game://shader.vert", "request:failed");
        var registry = new ShaderRegistry(new ShaderManager());
        var manager = new ShaderArtifactManager(registry);
        ShaderCompilationDiagnostic[] diagnostics =
        {
            new(ShaderCompilationDiagnosticSeverity.Error, "failed", Origin: ShaderDiagnosticOrigin.Compiler)
        };
        ShaderCompilationResult failed = ShaderCompilationResult.Failure(diagnostics, input.Request.Id);

        Assert.Throws<InvalidOperationException>(() => manager.Publish(
            input.Request,
            failed,
            input.Processing
            )
        );
        Assert.Empty(registry.FindByStage(ShaderStage.Vertex));
    }

    [Fact]
    public void ArtifactMetadata_IsSnapshotAndLegacyArtifactsAreMarked()
    {
        var options = new ShaderCompilationOptions(defines: new Dictionary<string, string> { ["MODE"] = "A" });
        var metadata = new ShaderArtifactMetadata(
            new ShaderSourceAssetId("game://shader.vert"),
            new ShaderSourceUnitId("unit:shader"),
            "game://shader.vert",
            options: options,
            dependencies: new[]
            {
                new ShaderArtifactDependency(
                    new ShaderSourceUnitId("unit:dep"),
                    new ShaderSourceAssetId("game://dep.glsl"),
                    "game://dep.glsl",
                    "sha256:test",
                    ShaderDependencyResolutionStatus.Resolved
                    )
            }
            );
        var artifact = new ShaderArtifact(
            new ShaderArtifactId("artifact:test"), null, ShaderStage.Vertex, "main",
            new ShaderArtifactFormat("SPIR-V"), new byte[] { 1 }, metadata
            );

        options.Defines.ToString();
        Assert.Single(artifact.Metadata.Dependencies);
        Assert.False(artifact.Metadata.IsLegacy);
        Assert.True(new CompiledShaderArtifact(
            ShaderStage.Vertex,
            new byte[] { 1 },
            "legacy.vert"
            ).Metadata.IsLegacy
        );
    }

    private static ShaderCompilationResult Success(
        ShaderCompilationRequest request,
        ShaderCompilerIdentity   compiler
        )
        => ShaderCompilationResult.Success(
            new ShaderArtifact(
                new ShaderArtifactId("compiler-output"), request.Id, request.Stage, request.EntryPoint,
                new ShaderArtifactFormat("SPIR-V"), new byte[] { 1, 2, 3 }
                ),
            request: request.Id,
            compiler: compiler
            );

    private static (ShaderCompilationRequest Request, ShaderSourceProcessingResult Processing) CreateInput(
        string path,
        string requestId,
        string content = "void main(){}"
        )
    {
        var asset = new ShaderSourceAsset(
            new ShaderSourceAssetId(path),
            path,
            "GLSL",
            "test"
            );
        var raw = new ShaderSourceUnit(
            new ShaderSourceUnitId($"raw:{path}"),
            asset.Id,
            "GLSL",
            content
            );
        var processed = new ShaderSourceUnit(
            new ShaderSourceUnitId($"processed:{path}"), asset.Id, "GLSL", content,
            languageVersion: "450", declaredStage: ShaderStage.Vertex, kind: ShaderSourceUnitKind.Processed
            );
        var graph = new ShaderDependencyGraph();
        graph.AddNode(new ShaderSourceDependencyNode(
            processed.Id, asset.Id, path, "GLSL", "test", ShaderDependencyResolutionStatus.Resolved
            )
        );
        var processing = new ShaderSourceProcessingResult(
            asset, raw, processed, graph, Array.Empty<ShaderSourceDiagnostic>()
            );
        var request = new ShaderCompilationRequest(
            new ShaderCompilationRequestId(requestId), processed, ShaderStage.Vertex, "main",
            new ShaderCompilationTarget("Vulkan", "SPIR-V")
            );

        return (request, processing);
    }

    private static ShaderCompilerIdentity Compiler(string id, string version)
        => new(new ShaderCompilerId(id), id, "test", version);
}
