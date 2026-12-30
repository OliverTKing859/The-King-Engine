using Silk.NET.Vulkan;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline;

using TKingEngine.Neutral.Graphics.Shader.Binding;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkDescriptor;

internal static class VulkanDescriptorTranslation
{
    public static DescriptorType ToDescriptorType(GraphicsResourceKind kind, GraphicsResourceAccess access)
        => kind switch
        {
            GraphicsResourceKind.UniformBuffer => DescriptorType.UniformBuffer,
            GraphicsResourceKind.StorageBuffer => DescriptorType.StorageBuffer,
            GraphicsResourceKind.SampledImage => DescriptorType.SampledImage,
            GraphicsResourceKind.StorageImage => DescriptorType.StorageImage,
            GraphicsResourceKind.Sampler => DescriptorType.Sampler,
            GraphicsResourceKind.CombinedImageSampler => DescriptorType.CombinedImageSampler,
            GraphicsResourceKind.TexelBuffer => access.HasFlag(GraphicsResourceAccess.Write)
                ? DescriptorType.StorageTexelBuffer
                : DescriptorType.UniformTexelBuffer,
            GraphicsResourceKind.InputAttachment => DescriptorType.InputAttachment,
            GraphicsResourceKind.AccelerationStructure => throw new NotSupportedException(
                "Acceleration structures require Vulkan acceleration-structure features that are not enabled by the current device."
                ),
            GraphicsResourceKind.Opaque => throw new NotSupportedException(
                "Opaque shader resources do not have a defined Vulkan descriptor mapping."
                ),
            _ => throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "The resource kind is not supported by Vulkan translation."
                )
        };

    public static DescriptorSetLayoutBinding ToBinding(
        GraphicsResourceBindingDescription description
        )
    {
        ArgumentNullException.ThrowIfNull(description);
        if (description.RuntimeArray)
            throw new NotSupportedException(
                "Runtime descriptor arrays require descriptor-indexing features that are not enabled by the current device."
                );

        return new DescriptorSetLayoutBinding
        {
            Binding = checked((uint)description.Key.Binding),
            DescriptorType = ToDescriptorType(description.Kind, description.Access),
            DescriptorCount = checked((uint)(description.ArrayCount ?? 1)),
            StageFlags = description.Visibility
                .Aggregate(ShaderStageFlags.None, (flags, stage) => flags | VulkanShaderStageTranslation.ToFlags(stage))
        };
    }
}
