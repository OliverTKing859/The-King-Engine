using Xunit;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Manager;
using TKingEngine.Modules.Shader.Program;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Variant;

namespace TKingEngine.Tests.Modules.Shader.Variant;

public sealed class ShaderVariantTests
{
    [Fact]
    public void Configuration_IsDeterministicAndDistinguishesMissingAndEmptyValues()
    {
        var ordered = new ShaderVariantDefineSet(new[]
        {
            new ShaderDefine("B", "2"),
            new ShaderDefine("A", "1")
        }
        );
        var reordered = new ShaderVariantDefineSet(new[]
        {
            new ShaderDefine("A", "1"),
            new ShaderDefine("B", "2")
        }
        );
        var missingValue = new ShaderVariantDefineSet(new[] { new ShaderDefine("FEATURE") });
        var emptyValue = new ShaderVariantDefineSet(new[] { new ShaderDefine("FEATURE", string.Empty) });

        Assert.Equal(ordered.Fingerprint, reordered.Fingerprint);
        Assert.NotEqual(missingValue.Fingerprint, emptyValue.Fingerprint);
        Assert.False(missingValue.Defines[0].HasValue);
        Assert.True(emptyValue.Defines[0].HasValue);
    }

    [Fact]
    public void Configuration_RejectsDuplicateDefines()
    {
        Assert.Throws<ArgumentException>(() => new ShaderVariantDefineSet(new[]
        {
            new ShaderDefine("MODE", "A"),
            new ShaderDefine("MODE", "B")
        }
        )
        );
    }

    [Fact]
    public void VariantRegistry_IsIdempotentAndRejectsConfigurationConflicts()
    {
        var registry = new ShaderVariantRegistry();
        var target = ShaderVariantTarget.ForSourceAsset(new ShaderSourceAssetId("game://shader.vert"));
        var first = new ShaderVariant(
            new ShaderVariantId("variant:quality"), target,
            new ShaderVariantDefineSet(new[] { new ShaderDefine("QUALITY", "LOW") })
            );
        var same = new ShaderVariant(
            new ShaderVariantId("variant:quality"), target,
            new ShaderVariantDefineSet(new[] { new ShaderDefine("QUALITY", "LOW") })
            );
        var different = new ShaderVariant(
            new ShaderVariantId("variant:quality"), target,
            new ShaderVariantDefineSet(new[] { new ShaderDefine("QUALITY", "HIGH") })
            );

        registry.Publish(first);
        registry.Publish(same);
        Assert.Throws<InvalidOperationException>(() => registry.Publish(different));
        Assert.Single(registry.FindByConfiguration(first.ConfigurationFingerprint));
    }

    [Fact]
    public void VariantConfiguration_IsMergedIntoEffectiveCompilationOptions()
    {
        var configuration = new ShaderVariantDefineSet(new[]
        {
            new ShaderDefine("FEATURE"),
            new ShaderDefine("MODE", "A")
        }
        );
        var request = new ShaderCompilationRequest(
            new ShaderCompilationRequestId("request:variant"),
            CreateSource(),
            ShaderStage.Vertex,
            "main",
            new ShaderCompilationTarget("Vulkan", "SPIR-V"),
            new ShaderVariantId("variant:test"),
            new ShaderCompilationOptions(defines: new Dictionary<string, string> { ["GENERAL"] = "1" }),
            configuration
            );

        Assert.Equal(configuration.Fingerprint, request.VariantConfiguration!.Fingerprint);
        Assert.Equal(string.Empty, request.Options.Defines["FEATURE"]);
        Assert.Equal("A", request.Options.Defines["MODE"]);
        Assert.Equal("1", request.Options.Defines["GENERAL"]);
    }

    [Fact]
    public void ProgramVariant_UsesExplicitExistingArtifactsWithoutCompiling()
    {
        var artifacts = new ShaderRegistry(new ShaderManager());
        ShaderArtifact vertex = Artifact("vertex", ShaderStage.Vertex);
        ShaderArtifact fragment = Artifact("fragment", ShaderStage.Fragment);
        artifacts.Publish(vertex);
        artifacts.Publish(fragment);

        var programs = new ShaderProgramRegistry();
        var baseComposer = new ShaderProgramComposer(artifacts, programs);
        var baseProgram = baseComposer.Compose(new GraphicsShaderProgramArtifactDefinition(
            new ShaderProgramDomainId("program:base"), new[]
            {
                new ShaderProgramArtifactReference(ShaderStage.Vertex, vertex.Id),
                new ShaderProgramArtifactReference(ShaderStage.Fragment, fragment.Id)
            }
            )
        );
        Assert.True(baseProgram.Succeeded);

        var variants = new ShaderVariantRegistry();
        variants.Publish(new ShaderVariant(
            new ShaderVariantId("variant:vertex"),
            ShaderVariantTarget.ForSourceAsset(new ShaderSourceAssetId("game://vertex.vert")),
            new ShaderVariantDefineSet(new[] { new ShaderDefine("SKINNED", "1") })
            )
        );
        variants.Publish(new ShaderVariant(
            new ShaderVariantId("variant:fragment"),
            ShaderVariantTarget.ForSourceAsset(new ShaderSourceAssetId("game://fragment.frag")),
            ShaderVariantDefineSet.Empty
            )
        );

        var programVariants = new ShaderProgramVariantRegistry();
        var composer = new ShaderProgramVariantComposer(
            programs,
            variants,
            artifacts,
            programVariants
            );
        ShaderProgramVariantCompositionResult result = composer.Compose(new ShaderProgramVariantArtifactDefinition(
            new ShaderProgramVariantDomainId("program-variant:skinned"),
            new ShaderProgramDomainId("program:base"),
            new[]
            {
                new ShaderProgramVariantAssignment(
                    ShaderStage.Vertex,
                    new ShaderVariantId("variant:vertex"),
                    vertex.Id
                    ),
                new ShaderProgramVariantAssignment(
                    ShaderStage.Fragment,
                    new ShaderVariantId("variant:fragment"),
                    fragment.Id
                    )
            }
            )
        );

        Assert.True(result.Succeeded);
        Assert.Equal(new ShaderProgramDomainId("program:base"), result.Variant!.Program);
        Assert.NotEqual(string.Empty, result.Variant.CompositionFingerprint);
    }

    private static IShaderSourceUnit CreateSource()
        => new ShaderSourceUnit(
            new ShaderSourceUnitId("processed:variant"),
            new ShaderSourceAssetId("game://variant.vert"),
            "GLSL",
            "void main(){}",
            kind: ShaderSourceUnitKind.Processed
            );

    private static ShaderArtifact Artifact(string name, ShaderStage stage)
        => new(
            new ShaderArtifactId($"artifact:{name}"), null, stage, "main",
            new ShaderArtifactFormat("SPIR-V"), new byte[] { 1, 2, 3 }
            );
}
