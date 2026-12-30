using Xunit;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Neutral.Graphics.Shader;
using TKingEngine.Neutral.Graphics.Shader.Binding;
using TKingEngine.Neutral.Graphics.Shader.Pipeline;

namespace TKingEngine.Tests.Graphics.Shader;

public sealed class GraphicsShaderPipelineContractTests
{
    [Fact]
    public void ResourceLayoutFingerprint_IsIndependentFromBindingOrder()
    {
        var vertex = new GraphicsResourceBindingDescription(
            new GraphicsResourceBindingKey(0, 0),
            GraphicsResourceKind.UniformBuffer,
            new[] { ShaderStage.Vertex }
            );
        var fragment = new GraphicsResourceBindingDescription(
            new GraphicsResourceBindingKey(0, 1),
            GraphicsResourceKind.CombinedImageSampler,
            new[] { ShaderStage.Fragment }
            );

        var first = new GraphicsResourceLayoutDescription(new[] { vertex, fragment });
        var second = new GraphicsResourceLayoutDescription(new[] { fragment, vertex });

        Assert.Equal(first.Fingerprint, second.Fingerprint);
    }

    [Fact]
    public void ResourceLayout_RejectsIncompatibleBindingsAndOverlappingPushConstants()
    {
        var binding = new GraphicsResourceBindingDescription(
            new GraphicsResourceBindingKey(0, 0),
            GraphicsResourceKind.StorageBuffer,
            new[] { ShaderStage.Compute }
            );

        var incompatible = new GraphicsResourceBindingDescription(
            new GraphicsResourceBindingKey(0, 0),
            GraphicsResourceKind.CombinedImageSampler,
            new[] { ShaderStage.Compute }
            );
        Assert.Throws<ArgumentException>(() => new GraphicsResourceLayoutDescription(new[] { binding, incompatible }));
        Assert.Throws<ArgumentException>(() => new GraphicsResourceLayoutDescription(
            Array.Empty<GraphicsResourceBindingDescription>(),
            new[]
            {
                new GraphicsPushConstantRequirement(
                    0,
                    16,
                    new HashSet<ShaderStage> { ShaderStage.Compute }
                    ),
                new GraphicsPushConstantRequirement(
                    8,
                    16,
                    new HashSet<ShaderStage> { ShaderStage.Compute }
                    )
            }
            )
        );
    }

    [Fact]
    public void GraphicsPipeline_RejectsComputeModules()
    {
        var layout = new PipelineLayoutDescription(Array.Empty<GraphicsResourceLayoutDescription>());
        var program = new GraphicsProgramReference(
            new ShaderProgramDomainId("program:graphics"),
            "sha256:program"
            );
        var compute = new GraphicsShaderModuleDescription(
            new ShaderArtifactId("artifact:compute"),
            new ShaderArtifactFormat("SPIR-V"),
            ShaderStage.Compute,
            "main"
            );

        Assert.Throws<ArgumentException>(() => new GraphicsPipelineContractDescription(
            program,
            layout,
            new[] { compute }
            )
        );
    }

    [Fact]
    public void ComputePipeline_RequiresComputeStageAndKeepsProgramFingerprint()
    {
        var layout = new PipelineLayoutDescription(Array.Empty<GraphicsResourceLayoutDescription>());
        var program = new GraphicsProgramReference(
            new ShaderProgramDomainId("program:compute"),
            "sha256:program"
            );
        var compute = new GraphicsShaderModuleDescription(
            new ShaderArtifactId("artifact:compute"),
            new ShaderArtifactFormat("non-spv-format"),
            ShaderStage.Compute,
            "dispatch"
            );

        var description = new ComputePipelineDescription(
            program,
            layout,
            compute,
            new GraphicsWorkgroupRequirements(
                8,
                8,
                1
                )
            );

        Assert.Equal(program, description.Program);
        Assert.False(string.IsNullOrWhiteSpace(description.ConfigurationFingerprint));
    }

    [Fact]
    public void ResourceBinding_MergesCompatibleStageVisibility()
    {
        var vertex = new GraphicsResourceBindingDescription(
            new GraphicsResourceBindingKey(0, 1),
            GraphicsResourceKind.UniformBuffer,
            new[] { ShaderStage.Vertex }
            );
        var fragment = new GraphicsResourceBindingDescription(
            new GraphicsResourceBindingKey(0, 1),
            GraphicsResourceKind.UniformBuffer,
            new[] { ShaderStage.Fragment }
            );

        var layout = new GraphicsResourceLayoutDescription(new[] { vertex, fragment });
        Assert.Single(layout.Bindings);
        Assert.Contains(ShaderStage.Vertex, layout.Bindings[0].Visibility);
        Assert.Contains(ShaderStage.Fragment, layout.Bindings[0].Visibility);
    }

    [Fact]
    public void ResourceLayout_CanRepresentAnExplicitEmptyLogicalSet()
    {
        var layout = new GraphicsResourceLayoutDescription(
            Array.Empty<GraphicsResourceBindingDescription>(),
            logicalSet: 2
            );

        Assert.Equal(2, layout.LogicalSet);
    }

    [Fact]
    public void PipelineLayout_NormalizesPushConstantsFromResourceLayouts()
    {
        var range = new GraphicsPushConstantRequirement(
            0,
            16,
            new HashSet<ShaderStage> { ShaderStage.Compute }
            );
        var resources = new GraphicsResourceLayoutDescription(
            Array.Empty<GraphicsResourceBindingDescription>(),
            new[] { range },
            logicalSet: 0
            );

        var layout = new PipelineLayoutDescription(new[] { resources });

        Assert.Single(layout.PushConstants);
        Assert.Equal(range, layout.PushConstants[0]);
    }
}
