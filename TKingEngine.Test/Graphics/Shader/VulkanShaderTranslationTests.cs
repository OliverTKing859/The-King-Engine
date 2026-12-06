using Silk.NET.Vulkan;
using TKingEngine.Graphics.Shader.Binding;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkDescriptor;
using TKingEngine.Internal.Shader.Stage;
using Xunit;

namespace TKingEngine.Test.Graphics.Shader;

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
        DescriptorType expected)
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
                GraphicsResourceAccess.Read | GraphicsResourceAccess.Write));
    }

    [Fact]
    public void UnsupportedResourceKinds_AreRejectedExplicitly()
    {
        Assert.Throws<NotSupportedException>(() => VulkanDescriptorTranslation.ToDescriptorType(
            GraphicsResourceKind.Opaque,
            GraphicsResourceAccess.Read));
        Assert.Throws<NotSupportedException>(() => VulkanDescriptorTranslation.ToDescriptorType(
            GraphicsResourceKind.AccelerationStructure,
            GraphicsResourceAccess.Read));
    }

    [Fact]
    public void RuntimeDescriptorArrays_AreRejectedWithoutDescriptorIndexing()
    {
        var description = new GraphicsResourceBindingDescription(
            new GraphicsResourceBindingKey(0, 2),
            GraphicsResourceKind.StorageBuffer,
            new[] { ShaderStage.Compute },
            runtimeArray: true);

        Assert.Throws<NotSupportedException>(() => VulkanDescriptorTranslation.ToBinding(description));
    }

    [Fact]
    public void ShaderStages_MapToVulkanStageFlags()
    {
        Assert.Equal(ShaderStageFlags.VertexBit, VulkanShaderStageTranslation.ToFlags(ShaderStage.Vertex));
        Assert.Equal(ShaderStageFlags.FragmentBit, VulkanShaderStageTranslation.ToFlags(ShaderStage.Fragment));
        Assert.Equal(ShaderStageFlags.ComputeBit, VulkanShaderStageTranslation.ToFlags(ShaderStage.Compute));
    }
}
