using Silk.NET.Vulkan;

using Xunit;

using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkDescriptor;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkVertex;

using TKingEngine.Neutral.Graphics.Pipeline;
using TKingEngine.Neutral.Graphics.Shader.Binding;

namespace TKingEngine.Tests.Graphics.Shader;

public sealed class VulkanShaderTranslationTests
{
    [Theory]
    [InlineData(GraphicsResourceKind.UniformBuffer, DescriptorType.UniformBuffer)]
    [InlineData(GraphicsResourceKind.StorageBuffer, DescriptorType.StorageBuffer)]
    [InlineData(GraphicsResourceKind.SampledImage, DescriptorType.SampledImage)]
    [InlineData(GraphicsResourceKind.StorageImage, DescriptorType.StorageImage)]
    [InlineData(GraphicsResourceKind.Sampler, DescriptorType.Sampler)]
    [InlineData(GraphicsResourceKind.CombinedImageSampler, DescriptorType.CombinedImageSampler)]
    [InlineData(GraphicsResourceKind.InputAttachment, DescriptorType.InputAttachment)]
    public void ResourceKinds_MapToVulkanDescriptorTypes(
        GraphicsResourceKind kind,
        DescriptorType       expected
        )
    {
        Assert.Equal(expected, VulkanDescriptorTranslation.ToDescriptorType(kind, GraphicsResourceAccess.Read));
    }

    [Fact]
    public void StorageTexelBuffer_UsesWritableDescriptorType()
    {
        Assert.Equal(
            DescriptorType.StorageTexelBuffer,
            VulkanDescriptorTranslation.ToDescriptorType(
                GraphicsResourceKind.TexelBuffer,
                GraphicsResourceAccess.Read | GraphicsResourceAccess.Write
                )
            );
    }

    [Fact]
    public void UnsupportedResourceKinds_AreRejectedExplicitly()
    {
        Assert.Throws<NotSupportedException>(() => VulkanDescriptorTranslation.ToDescriptorType(
            GraphicsResourceKind.Opaque,
            GraphicsResourceAccess.Read
            )
        );
        Assert.Throws<NotSupportedException>(() => VulkanDescriptorTranslation.ToDescriptorType(
            GraphicsResourceKind.AccelerationStructure,
            GraphicsResourceAccess.Read
            )
        );
    }

    [Fact]
    public void RuntimeDescriptorArrays_AreRejectedWithoutDescriptorIndexing()
    {
        var description = new GraphicsResourceBindingDescription(
            new GraphicsResourceBindingKey(0, 2),
            GraphicsResourceKind.StorageBuffer,
            new[] { ShaderStage.Compute },
            runtimeArray: true
            );

        Assert.Throws<NotSupportedException>(() => VulkanDescriptorTranslation.ToBinding(description));
    }

    [Fact]
    public void ShaderStages_MapToVulkanStageFlags()
    {
        Assert.Equal(ShaderStageFlags.VertexBit, VulkanShaderStageTranslation.ToFlags(ShaderStage.Vertex));
        Assert.Equal(ShaderStageFlags.FragmentBit, VulkanShaderStageTranslation.ToFlags(ShaderStage.Fragment));
        Assert.Equal(ShaderStageFlags.ComputeBit, VulkanShaderStageTranslation.ToFlags(ShaderStage.Compute));
    }

    [Fact]
    public void PerInstanceVertexLayout_UsesVulkanInstanceInputRate()
    {
        var layout = new GraphicsVertexLayout(
            new[] { new MeshVertexElement(
                "POSITION",
                3,
                MeshVertexElementFormat.Float32,
                0,
                0
                ) },
            stride: 12,
            inputRate: GraphicsVertexInputRate.Instance
            );

        Assert.Equal(VertexInputRate.Instance, VulkanVertexDescription.GetBindingDescription(layout).InputRate);
    }

    [Fact]
    public void DefaultVertexLayout_UsesVulkanVertexInputRate()
    {
        var layout = new GraphicsVertexLayout(
            new[] { new MeshVertexElement(
                "POSITION",
                3,
                MeshVertexElementFormat.Float32,
                0,
                0
                ) },
            stride: 12
            );

        Assert.Equal(VertexInputRate.Vertex, VulkanVertexDescription.GetBindingDescription(layout).InputRate);
    }
}
