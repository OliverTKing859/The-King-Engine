using Xunit;

using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Infrastructure.ShaderCompiler.Shaderc;

namespace TKingEngine.Tests.Modules.Shader.Compiler;

public sealed class ShaderCompilerContractTests
{
    [Fact]
    public void Shaderc_ExposesStableIdentityAndActualCapabilities()
    {
        var compiler = new ShadercShaderCompiler();

        Assert.Equal("shaderc", compiler.Descriptor.Identity.Id.Value);
        Assert.Equal("Shaderc via Silk.NET", compiler.Descriptor.Identity.Technology);
        Assert.Contains(ShaderStage.Vertex, compiler.Capabilities.Stages);
        Assert.Contains(ShaderStage.Fragment, compiler.Capabilities.Stages);
        Assert.DoesNotContain(ShaderStage.Compute, compiler.Capabilities.Stages);
        Assert.Contains(
            compiler.Capabilities.OutputFormats,
            format => format.Value == "SPIR-V"
            );
    }

    [Fact]
    public void Capabilities_AssessSupportedAndUnsupportedCombinations()
    {
        var compiler = new ShadercShaderCompiler();
        ShaderSourceUnit source = CreateSource(ShaderStage.Vertex);

        var supported = new ShaderCompilationRequest(
            new ShaderCompilationRequestId("request:supported"),
            source,
            ShaderStage.Vertex,
            "main",
            new ShaderCompilationTarget("Vulkan", "SPIR-V")
            );

        var unsupportedStage = new ShaderCompilationRequest(
            new ShaderCompilationRequestId("request:compute"),
            source,
            ShaderStage.Compute,
            "main",
            new ShaderCompilationTarget("Vulkan", "SPIR-V")
            );

        Assert.True(compiler.Capabilities.Assess(supported).IsSupported);
        ShaderCapabilityAssessment assessment = compiler.Capabilities.Assess(unsupportedStage);
        Assert.False(assessment.IsSupported);
        Assert.Contains(assessment.Issues, issue => issue.Kind == ShaderCapabilityIssueKind.UnsupportedStage);
    }

    [Fact]
    public void CompilationResult_EnforcesArtifactAndDiagnosticInvariants()
    {
        var artifact = new ShaderArtifact(
            new ShaderArtifactId("artifact:test"),
            new ShaderCompilationRequestId("request:test"),
            ShaderStage.Vertex,
            "main",
            new ShaderArtifactFormat("test-format"),
            new byte[] { 1, 2, 3 }
            );

        ShaderCompilationResult success = ShaderCompilationResult.Success(artifact);
        Assert.True(success.Succeeded);
        Assert.Same(artifact, success.Artifact);

        ShaderCompilationResult failure = ShaderCompilationResult.Failure(
            new[]
            {
                new ShaderCompilationDiagnostic(
                    ShaderCompilationDiagnosticSeverity.Error,
                    "invalid source",
                    Code: "TEST"
                    )
            }
            );

        Assert.False(failure.Succeeded);
        Assert.Null(failure.Artifact);
        Assert.Single(failure.Diagnostics);

        Assert.Throws<ArgumentException>(() => ShaderCompilationResult.Failure(
            new[]
            {
                new ShaderCompilationDiagnostic(ShaderCompilationDiagnosticSeverity.Warning, "warning only")
            }
            )
        );
    }

    [Fact]
    public void Shaderc_InvalidSource_ReturnsNeutralDiagnosticsWithoutArtifact()
    {
        var compiler = new ShadercShaderCompiler();
        var source = new ShaderSourceUnit(
            new ShaderSourceUnitId("source:invalid"),
            new ShaderSourceAssetId("game://shaders/invalid.vert"),
            "GLSL",
            "this is not valid GLSL",
            format: "GLSL",
            declaredStage: ShaderStage.Vertex
            );
        var request = new ShaderCompilationRequest(
            new ShaderCompilationRequestId("request:invalid"),
            source,
            ShaderStage.Vertex,
            "main",
            new ShaderCompilationTarget("Vulkan", "SPIR-V")
            );

        ShaderCompilationResult result = compiler.Compile(request);

        Assert.False(result.Succeeded);
        Assert.Null(result.Artifact);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Severity == ShaderCompilationDiagnosticSeverity.Error);
        Assert.All(result.Diagnostics, diagnostic =>
            Assert.DoesNotContain("Silk.NET.Shaderc", diagnostic.Message)
        );
    }

    private static ShaderSourceUnit CreateSource(ShaderStage stage)
        => new(
            new ShaderSourceUnitId($"source:{stage}"),
            new ShaderSourceAssetId("game://shaders/test.glsl"),
            "GLSL",
            "void main() { }",
            format: "GLSL",
            declaredStage: stage
            );
}
