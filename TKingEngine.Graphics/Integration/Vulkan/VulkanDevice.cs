using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Graphics.Commands;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;

using TKingEngine.Graphics.Integration.Vulkan.VkCommand.VkCommandBuffer;
using TKingEngine.Graphics.Integration.Vulkan.VkCommand.VkCommandPool;
using TKingEngine.Graphics.Integration.Vulkan.VkCommand.VkCommandRecorder;
using TKingEngine.Graphics.Integration.Vulkan.VkDevice.VkPhysicalDevice;
using TKingEngine.Graphics.Integration.Vulkan.VkResource.VkBuffer;
using TKingEngine.Graphics.Integration.Vulkan.VkResource.VkImage;
using TKingEngine.Graphics.Commands.Encoder;

namespace TKingEngine.Graphics.Integration.Vulkan
{
    internal sealed class VulkanGraphicsDevice : GraphicsDevice
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger _logger;

        private readonly Vk      _vkApi;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanPhysicalLogicalDevice   NativeDevice    { get; }

        public VulkanCommandPool             CommandPool     { get; }

        public VulkanCommandBuffer           CommandBuffer   { get; }

        public VulkanCommandRecorder         CommandRecorder { get; }

        public override GraphicsAdapter      Adapter         { get; }

        public override GraphicsCapabilities Capabilities    { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanGraphicsDevice(
            Vk                          vkApi,
            VulkanPhysicalLogicalDevice nativeDevice,
            ILogger                     logger
            )
        {
            this._vkApi   = vkApi;
            this._logger  = logger;

            NativeDevice = nativeDevice;

            CommandPool  = new VulkanCommandPool(
                vkApi,
                nativeDevice.LogicalDevice,
                nativeDevice.GraphicsFamily,
                logger
            );

            CommandBuffer = new VulkanCommandBuffer(
                vkApi,
                nativeDevice.LogicalDevice,
                CommandPool.Handle,
                logger
            );

            CommandRecorder = new VulkanCommandRecorder(vkApi, logger);

            Adapter = new GraphicsAdapter
            {
                Name              = nativeDevice.DeviceName,
                VendorId          = new GraphicsVendorId(nativeDevice.DeviceVendorId),
                IsSoftwareAdapter = nativeDevice.DeviceType == PhysicalDeviceType.Cpu
            };

            Capabilities = new GraphicsCapabilities
            {
                Limits   = BuildDeviceLimits(nativeDevice.DeviceLimits),
                Features = BuildFeatureSupport(nativeDevice.EnabledFeatures)
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE AND COMMAND CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsBuffer CreateBuffer(
            GraphicsBufferDescriptor descriptor,
            ReadOnlySpan<byte>       data
            )
            => new VulkanBuffer(
                this,
                _vkApi,
                NativeDevice.LogicalDevice,
                NativeDevice.PhysicalDevice,
                descriptor,
                data,
                _logger
            );

        public override GraphicsImage CreateImage(GraphicsImageDescriptor descriptor, ReadOnlySpan<byte> data)
            => new VulkanImage(
                this,
                _vkApi,
                NativeDevice.LogicalDevice,
                NativeDevice.PhysicalDevice,
                descriptor,
                data,
                _logger
        );

        public override GraphicsImageView CreateImageView(GraphicsImageViewDescriptor descriptor)
            => new VulkanImageView(
                this,
                _vkApi,
                NativeDevice.LogicalDevice,
                descriptor
        );

        public override GraphicsSampler CreateSampler(GraphicsSamplerDescriptor descriptor)
            => new VulkanSampler(
                this,
                _vkApi,
                NativeDevice.LogicalDevice,
                descriptor
        );

        public override GraphicsCommandEncoder CreateCommandEncoder()
            => new RecordingGraphicsCommandEncoder(this);

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public override void WaitIdle()
            => NativeDevice.WaitIdle();

        public override void Dispose()
        {
            CommandBuffer.Dispose();
            CommandPool.Dispose();
            NativeDevice.Dispose();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CAPABILITY CONVERSION
        // ════════════════════════════════════════════════════════════════════════════════
        private static GraphicsDeviceLimits BuildDeviceLimits(PhysicalDeviceLimits limits)
            => new()
            {
                MaxTextureDimension2D = limits.MaxImageDimension2D,
                MaxTextureDimension3D = limits.MaxImageDimension3D,
                MaxUniformBufferRange = limits.MaxUniformBufferRange,
                MaxStorageBufferRange = limits.MaxStorageBufferRange,
                MaxColorSamples       = DeriveMaxColorSamples(limits.FramebufferColorSampleCounts)
            };

        private static GraphicsFeatureSupport BuildFeatureSupport(PhysicalDeviceFeatures enabled)
            => new()
            {
                GeometryShaders    = enabled.GeometryShader,
                TessellationShader = enabled.TessellationShader,
                MultiDrawIndirect  = enabled.MultiDrawIndirect,
                SamplerAnisotropy  = enabled.SamplerAnisotropy
            };

        /// <summary>
        ///     Derives the maximum MSAA sample count for color framebuffer attachments
        ///     from the <see cref="SampleCountFlags"/> bitmask returned by Vulkan.
        ///     Returns the integer value of the highest set sample-count bit.
        /// </summary>
        private static int DeriveMaxColorSamples(SampleCountFlags flags)
        {
            if ((flags & SampleCountFlags.Count64Bit) != 0) return 64;
            if ((flags & SampleCountFlags.Count32Bit) != 0) return 32;
            if ((flags & SampleCountFlags.Count16Bit) != 0) return 16;
            if ((flags & SampleCountFlags.Count8Bit)  != 0) return 8;
            if ((flags & SampleCountFlags.Count4Bit)  != 0) return 4;
            if ((flags & SampleCountFlags.Count2Bit)  != 0) return 2;
            return 1;
        }
    }
}
