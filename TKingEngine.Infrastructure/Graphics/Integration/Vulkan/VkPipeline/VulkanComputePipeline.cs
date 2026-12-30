using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKShader;

using TKingEngine.Neutral.Graphics.Shader.Pipeline;

using VkDeviceHandle = Silk.NET.Vulkan.Device;
using VulkanPipeline = Silk.NET.Vulkan.Pipeline;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline;

/// <summary>Owns a native Vulkan compute pipeline created from the neutral compute description.</summary>
internal sealed unsafe class VulkanComputePipeline : IDisposable
{
    private readonly Vk             _vk;
    private readonly VkDeviceHandle _device;
    private          bool           _disposed;

    public VulkanPipeline Handle { get; private set; }
    public PipelineLayout Layout { get; }

    public VulkanComputePipeline(
        Vk                         vk,
        VkDeviceHandle             device,
        ComputePipelineDescription description,
        VulkanShaderBinary         shaderModule,
        PipelineLayout             layout
        )
    {
        _vk     = vk;
        _device = device;
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(shaderModule);
        if (description.ShaderModule.Stage != ShaderStage.Compute)
            throw new ArgumentException(
                "The compute pipeline description must contain a compute shader.",
                nameof(description)
                );

        if (shaderModule.Stage != ShaderStage.Compute)
            throw new ArgumentException(
                "The supplied shader module is not a compute shader.",
                nameof(shaderModule)
                );

        byte* entryPoint = (byte*)SilkMarshal.StringToPtr(shaderModule.EntryPoint);
        try
        {
            PipelineShaderStageCreateInfo stage = new()
            {
                SType = StructureType.PipelineShaderStageCreateInfo,
                Stage = ShaderStageFlags.ComputeBit,
                Module = shaderModule.Handle,
                PName = entryPoint
            };
            ComputePipelineCreateInfo createInfo = new()
            {
                SType = StructureType.ComputePipelineCreateInfo,
                Stage = stage,
                Layout = layout
            };
            Check(_vk.CreateComputePipelines(
                _device,
                default,
                1,
                &createInfo,
                null,
                out VulkanPipeline pipeline
                ),
                "Failed to create Vulkan compute pipeline."
            );
            Handle = pipeline;
            Layout = layout;
        }

        finally
        {
            SilkMarshal.Free((nint)entryPoint);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (Handle.Handle != 0)
            _vk.DestroyPipeline(
                _device,
                Handle,
                null
                );
        Handle = default;
    }

    private static void Check(Result result, string message)
    {
        if (result != Result.Success)
            throw new InvalidOperationException(
                $"{message} Vulkan result: {result}"
                );
    }
}
