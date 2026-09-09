using Silk.NET.Vulkan;
using TKingEngine.Graphics.Commands;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkCommand.VkCommandBuffer;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkCommand.VkCommandPool;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkCommand.VkCommandRecorder;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkDevice.VkPhysicalDevice;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkBuffer;
using TKingEngine.API.Infrastructure.Logger;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan
{
    internal sealed class VulkanGraphicsDevice : GraphicsDevice
    {
        private readonly Vk vkApi;
        private readonly ILogger logger;

        public VulkanPhysicalLogicalDevice NativeDevice { get; }

        public VulkanCommandPool CommandPool { get; }

        public VulkanCommandBuffer CommandBuffer { get; }

        public VulkanCommandRecorder CommandRecorder { get; }

        public override GraphicsAdapter Adapter { get; }

        public override GraphicsCapabilities Capabilities { get; }

        public VulkanGraphicsDevice(
            Vk vkApi,
            VulkanPhysicalLogicalDevice nativeDevice,
            ILogger logger)
        {
            this.vkApi = vkApi;
            this.logger = logger;
            NativeDevice = nativeDevice;

            CommandPool = new VulkanCommandPool(
                vkApi,
                nativeDevice.LogicalDevice,
                nativeDevice.GraphicsFamily,
                logger);

            CommandBuffer = new VulkanCommandBuffer(
                vkApi,
                nativeDevice.LogicalDevice,
                CommandPool.Handle,
                logger);

            CommandRecorder = new VulkanCommandRecorder(vkApi, logger);

            Adapter = new GraphicsAdapter("Vulkan Adapter");
            Capabilities = new GraphicsCapabilities
            {
                SupportsGraphics = true,
                SupportsPresentation = true,
                SupportsResourceBinding = false,
                SupportsPipelines = true,
                SupportsCommandEncoding = true
            };
        }

        public override GraphicsBuffer CreateBuffer(
            GraphicsBufferDescriptor descriptor,
            ReadOnlySpan<byte> data)
            => new VulkanBuffer(
                this,
                vkApi,
                NativeDevice.LogicalDevice,
                NativeDevice.PhysicalDevice,
                descriptor,
                data,
                logger);

        public override GraphicsCommandEncoder CreateCommandEncoder()
            => throw new NotSupportedException("The legacy Vulkan render path does not expose a GraphicsCommandEncoder yet.");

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
