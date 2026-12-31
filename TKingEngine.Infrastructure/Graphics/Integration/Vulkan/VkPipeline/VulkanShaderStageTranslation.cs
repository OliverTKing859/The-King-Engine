using Silk.NET.Vulkan;

using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline;

internal static class VulkanShaderStageTranslation
{
    public static ShaderStageFlags ToFlags(ShaderStage stage)
        => stage switch
        {
            ShaderStage.Vertex => ShaderStageFlags.VertexBit,
            ShaderStage.TessellationControl => ShaderStageFlags.TessellationControlBit,
            ShaderStage.TessellationEvaluation => ShaderStageFlags.TessellationEvaluationBit,
            ShaderStage.Geometry => ShaderStageFlags.GeometryBit,
            ShaderStage.Fragment => ShaderStageFlags.FragmentBit,
            ShaderStage.Compute => ShaderStageFlags.ComputeBit,
            _ => throw new ArgumentOutOfRangeException(
                nameof(stage),
                stage,
                "The shader stage is not supported by Vulkan translation."
                )
        };
}
