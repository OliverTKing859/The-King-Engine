using Xunit;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Tests.Modules.Shader.Domain;

public sealed class ShaderDomainContractTests
{
    [Fact]
    public void IdentityTypes_AreDistinctAndRejectInvalidValues()
    {
        ShaderSourceAssetId assetId = new("game://shaders/test.vert");
        ShaderSourceUnitId unitId = new("unit:test");

        Assert.NotEqual(assetId.Value, unitId.Value);
        Assert.True(assetId.IsValid);
        Assert.True(unitId.IsValid);
        Assert.Throws<ArgumentException>(() => new ShaderArtifactId(" "));
        Assert.False(default(ShaderProgramDomainId).IsValid);
    }

    [Fact]
    public void SourceAssetAndSourceUnit_AreSeparateConcepts()
    {
        var asset = new ShaderSourceAsset(
            new ShaderSourceAssetId("game://shaders/test.vert"),
            "game://shaders/test.vert",
            sourceLanguage: "GLSL",
            provenance: "game"
            );

        var unit = new ShaderSourceUnit(
            new ShaderSourceUnitId("unit:test:1"),
            asset.Id,
            "GLSL",
            "void main() { }"
            );

        Assert.Equal(asset.Id, unit.SourceAsset);
        Assert.Equal("void main() { }", unit.Content);
        Assert.NotEqual(asset.Id.Value, unit.Id.Value);
    }

    [Fact]
    public void CompilationRequest_ContainsNeutralCompilationIntent()
    {
        var request = new ShaderCompilationRequest(
            new ShaderCompilationRequestId("request:test"),
            new ShaderSourceUnitId("unit:test"),
            ShaderStage.Compute,
            "main",
            new ShaderCompilationTarget(
                "generic-gpu",
                "generic-binary",
                "profile-1"
                )
            );

        Assert.Equal(ShaderStage.Compute, request.Stage);
        Assert.Equal("main", request.EntryPoint);
        Assert.Equal("generic-gpu", request.Target.Api);
        Assert.Equal("generic-binary", request.Target.Format);
        Assert.Null(request.Variant);
    }

    [Fact]
    public void Artifact_IsFormatNeutralAndCopiesBytecode()
    {
        byte[] bytes = [1, 2, 3, 4];
        var artifact = new ShaderArtifact(
            new ShaderArtifactId("artifact:test"),
            new ShaderCompilationRequestId("request:test"),
            ShaderStage.Vertex,
            "main",
            new ShaderArtifactFormat("generic-binary"),
            bytes
            );

        bytes[0] = 99;

        Assert.Equal((byte)1, artifact.Data.Span[0]);
        Assert.Equal("generic-binary", artifact.Format.Value);
        Assert.Equal(ShaderStage.Vertex, artifact.Stage);
        Assert.Equal("main", artifact.EntryPoint);
    }

    [Fact]
    public void LegacyCompiledArtifact_ImplementsNeutralArtifactContract()
    {
        IShaderArtifact artifact = new CompiledShaderArtifact(
            ShaderStage.Fragment,
            new byte[] { 1, 2, 3, 4 },
            "test.frag",
            "main",
            "legacy-format"
            );

        Assert.True(artifact.Id.IsValid);
        Assert.Null(artifact.Request);
        Assert.Equal("legacy-format", artifact.Format.Value);
        Assert.Equal(artifact.Data, artifact is CompiledShaderArtifact compiled
            ? compiled.Bytecode
            : default
        );
    }

    [Fact]
    public void ProgramVariantAndPipeline_RemainDistinctLogicalConcepts()
    {
        var program = new ComposedShaderProgram(
            new ShaderProgramDomainId("program:compute"),
            ShaderProgramExecutionKind.Compute,
            "compute program"
            );
        var variant = new ShaderVariant(
            new ShaderVariantId("variant:default"),
            ShaderVariantTarget.ForProgram(program.Id),
            new Dictionary<string, string> { ["MODE"] = "DEFAULT" }
            );
        var pipeline = new ShaderPipeline(
            new ShaderPipelineId("pipeline:compute"),
            program.Id
            );

        Assert.Equal(ShaderProgramExecutionKind.Compute, program.Kind);
        Assert.Equal(program.Id, variant.Target.Program);
        Assert.Equal(program.Id, pipeline.Program);
        Assert.NotSame(program, pipeline);
    }

    [Fact]
    public void DomainObjects_RejectDefaultIdentities()
    {
        Assert.Throws<ArgumentException>(() => new ShaderSourceAsset(
            default,
            "game://shaders/test.vert"
            )
        );

        Assert.Throws<ArgumentException>(() => new ComposedShaderProgram(
            default,
            ShaderProgramExecutionKind.Graphics
            )
        );

        Assert.Throws<ArgumentException>(() => new ShaderPipeline(
            new ShaderPipelineId("pipeline:test"),
            default
            )
        );
    }
}
