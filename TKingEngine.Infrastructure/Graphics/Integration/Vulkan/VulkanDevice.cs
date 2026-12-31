using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkCommand.VkCommandBuffer;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkCommand.VkCommandPool;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkCommand.VkCommandRecorder;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkDevice.VkPhysicalDevice;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkMemory;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkBuffer;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkImage;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkTransfer;

using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Commands;
using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Sampler;
using TKingEngine.Neutral.Graphics.Transfer;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan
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
        public VulkanPhysicalLogicalDevice   NativeDevice        { get; }
        public VulkanCommandPool             CommandPool         { get; }
        public VulkanCommandBuffer           CommandBuffer       { get; }
        public VulkanCommandRecorder         CommandRecorder     { get; }
        public VulkanMemoryAllocator         MemoryAllocator     { get; }
        public VulkanCommandPool             TransferCommandPool { get; }

        public override GraphicsAdapter      Adapter      { get; }
        public override GraphicsCapabilities Capabilities { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanGraphicsDevice(
            Vk                          vkApi,
            VulkanPhysicalLogicalDevice nativeDevice,
            ILogger                     logger
            )
        {
            _vkApi  = vkApi;
            _logger = logger;

            NativeDevice = nativeDevice;

            CommandPool = new VulkanCommandPool(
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

            MemoryAllocator = new VulkanMemoryAllocator(
                vkApi,
                nativeDevice.LogicalDevice,
                nativeDevice.PhysicalDevice,
                logger
                );

            TransferCommandPool = new VulkanCommandPool(
                vkApi,
                nativeDevice.LogicalDevice,
                nativeDevice.GraphicsFamily,
                logger,
                CommandPoolCreateFlags.TransientBit | CommandPoolCreateFlags.ResetCommandBufferBit
                );

            Adapter = new GraphicsAdapter
            {
                Name              = nativeDevice.DeviceName,
                VendorId          = new GraphicsVendorId(nativeDevice.DeviceVendorId),
                IsSoftwareAdapter = nativeDevice.DeviceType == PhysicalDeviceType.Cpu
            };

            Capabilities = new GraphicsCapabilities
            {
                Limits   = BuildDeviceLimits(nativeDevice.DeviceLimits),
                Features = BuildFeatureSupport(nativeDevice.EnabledFeatures),
                Transfer = new GraphicsTransferCapabilities
                {
                    HasDedicatedTransferQueue     = false, // single graphics queue for now
                    SupportsAsynchronousTransfers = true
                }
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE CREATION — NO DATA
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor descriptor)
            => new VulkanBuffer(
                _vkApi,
                NativeDevice.LogicalDevice,
                MemoryAllocator,
                descriptor,
                _logger
                );

        public override GraphicsImage CreateImage(GraphicsImageDescriptor descriptor)
            => new VulkanImage(
                _vkApi,
                NativeDevice.PhysicalDevice,
                NativeDevice.LogicalDevice,
                MemoryAllocator,
                descriptor,
                _logger
                );

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE CREATION — CONVENIENCE (WITH DATA)
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsBuffer CreateBuffer(
            GraphicsBufferDescriptor descriptor,
            ReadOnlySpan<byte>       data
            )
        {
            if (VulkanBuffer.UsesHostVisibleMemory(descriptor))
            {
                // Host-visible: direct map-copy, no transfer needed.
                return new VulkanBuffer(
                    _vkApi, NativeDevice.LogicalDevice,
                    MemoryAllocator, descriptor, data, _logger
                    );
            }

            // Device-local: allocate, then perform a synchronous staged transfer.
            VulkanBuffer buffer = (VulkanBuffer)CreateBuffer(descriptor);
            SynchronousUploadBuffer(buffer, data);

            return buffer;
        }

        public override GraphicsImage CreateImage(
            GraphicsImageDescriptor descriptor,
            ReadOnlySpan<byte>      data
            )
        {
            // The upload funnel validates that data matches the described image.
            // A rejected request must not leave an allocated image behind.
            VulkanImage image = (VulkanImage)CreateImage(descriptor);
            try
            {
                SynchronousUploadImage(image, data);
            }

            catch
            {
                image.Dispose();
                throw;
            }

            return image;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REMAINING RESOURCE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsImageView CreateImageView(
            GraphicsImage               image,
            GraphicsImageViewDescriptor descriptor
            )
            => new VulkanImageView(
                this,
                _vkApi,
                NativeDevice.LogicalDevice,
                image,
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
        // TRANSFER
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsTransferBatch CreateTransferBatch()
            => new VulkanTransferBatch(
                this,
                _vkApi,
                NativeDevice.LogicalDevice,
                NativeDevice.GraphicsQueue,
                TransferCommandPool.Handle,
                MemoryAllocator
                );

        public override unsafe void WriteBuffer(GraphicsBuffer buffer, ReadOnlySpan<byte> data)
        {
            if (buffer is not VulkanBuffer vkBuffer)
                throw new InvalidOperationException(
                    "WriteBuffer: buffer must be a VulkanBuffer."
                    );

            if (!vkBuffer.AllowsCpuWrite)
                throw new InvalidOperationException(
                    $"WriteBuffer: buffer with usage {vkBuffer.Descriptor.Usage} does not allow CPU writes."
                    );

            if (vkBuffer.MappedPointer is null)
                throw new InvalidOperationException(
                    "WriteBuffer: backend did not provide a writable mapping."
                    );

            if ((ulong)data.Length > vkBuffer.SizeInBytes)
                throw new ArgumentException(
                    $"WriteBuffer: data length ({data.Length}) exceeds buffer size ({vkBuffer.SizeInBytes}).",
                    nameof(data)
                    );

            if (data.IsEmpty)
                return;

            fixed (byte* src = data)
                System.Buffer.MemoryCopy(
                    src,
                    vkBuffer.MappedPointer,
                    (long)vkBuffer.SizeInBytes,
                    data.Length
                    );
        }

        public override unsafe GraphicsTransferFence CreateQueueFence()
        {
            FenceCreateInfo fenceInfo = new() { SType = StructureType.FenceCreateInfo };
            if (_vkApi.CreateFence(
                NativeDevice.LogicalDevice,
                ref fenceInfo,
                null,
                out Fence fence
                ) != Result.Success)
                throw new InvalidOperationException(
                    "VulkanGraphicsDevice: Failed to create queue fence."
                    );

            // Submit a no-op to the graphics queue so the fence signals after all prior work.
            SubmitInfo submit = new() { SType = StructureType.SubmitInfo };
            _vkApi.QueueSubmit(
                NativeDevice.GraphicsQueue,
                1,
                ref submit,
                fence
                );

            return new VulkanTransferFence(
                _vkApi,
                NativeDevice.LogicalDevice,
                fence,
                commandBuffer: default,
                commandPool:   default,
                stagingBuffers: VulkanTransferFence.EmptyStagingBuffers
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public override void WaitIdle()
            => NativeDevice.WaitIdle();

        public override void Dispose()
        {
            CommandBuffer.Dispose();
            TransferCommandPool.Dispose();
            CommandPool.Dispose();
            MemoryAllocator.Dispose();
            NativeDevice.Dispose();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SYNCHRONOUS UPLOAD HELPERS  (used only by convenience CreateBuffer/CreateImage)
        // ════════════════════════════════════════════════════════════════════════════════
        private void SynchronousUploadBuffer(VulkanBuffer destination, ReadOnlySpan<byte> data)
        {
            using GraphicsTransferBatch batch = CreateTransferBatch();
            batch.UploadBuffer(destination, data);
            using GraphicsTransferFence fence = batch.Submit();
            fence.Wait();
        }

        private void SynchronousUploadImage(VulkanImage destination, ReadOnlySpan<byte> data)
        {
            using GraphicsTransferBatch batch = CreateTransferBatch();
            batch.UploadImage(destination, data);
            using GraphicsTransferFence fence = batch.Submit();
            fence.Wait();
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
                MaxColorSamples       = DeriveMaxColorSamples(limits.FramebufferColorSampleCounts),
                MaxSamplerAnisotropy  = limits.MaxSamplerAnisotropy
            };

        private static GraphicsFeatureSupport BuildFeatureSupport(PhysicalDeviceFeatures enabled)
            => new()
            {
                GeometryShaders    = enabled.GeometryShader,
                TessellationShader = enabled.TessellationShader,
                MultiDrawIndirect  = enabled.MultiDrawIndirect,
                SamplerAnisotropy  = enabled.SamplerAnisotropy,
                FillModeNonSolid   = enabled.FillModeNonSolid
            };

        private static int DeriveMaxColorSamples(SampleCountFlags flags)
        {
            if ((flags & SampleCountFlags.Count64Bit) != 0)
                return 64;

            if ((flags & SampleCountFlags.Count32Bit) != 0)
                return 32;

            if ((flags & SampleCountFlags.Count16Bit) != 0)
                return 16;

            if ((flags & SampleCountFlags.Count8Bit)  != 0)
                return 8;

            if ((flags & SampleCountFlags.Count4Bit)  != 0)
                return 4;

            if ((flags & SampleCountFlags.Count2Bit)  != 0)
                return 2;

            return 1;
        }
    }
}
