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

            Adapter      = new GraphicsAdapter("Vulkan Adapter");

            Capabilities = new GraphicsCapabilities
            {
                SupportsGraphics        = true,
                SupportsPresentation    = true,
                SupportsResourceBinding = false,
                SupportsPipelines       = true,
                SupportsCommandEncoding = true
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
    }
}
