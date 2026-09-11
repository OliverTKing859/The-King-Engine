using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkBuffer;
using TKingEngine.Graphics.API.SilkNet.Vulkan;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkImage
{
    /// <summary>
    /// Vulkan implementation of the neutral graphics image contract.
    /// </summary>
    internal sealed unsafe class VulkanImage : GraphicsImage
    {
        private readonly Vk vkApi;
        private readonly VkDeviceHandle vkDevice;
        private readonly PhysicalDevice physicalDevice;
        private readonly ILogger logger;
        private bool isDisposed;

        public VulkanImage(
            GraphicsDevice device,
            Vk vkApi,
            VkDeviceHandle vkDevice,
            PhysicalDevice physicalDevice,
            GraphicsImageDescriptor descriptor,
            ReadOnlySpan<byte> data,
            ILogger logger)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
            this.vkApi = vkApi;
            this.vkDevice = vkDevice;
            this.physicalDevice = physicalDevice;
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            ArgumentNullException.ThrowIfNull(descriptor);
            if (!descriptor.IsValid)
                throw new ArgumentException("Graphics image descriptor is invalid.", nameof(descriptor));

            Descriptor = descriptor;
            CreateImage();
            Upload(data);
        }

        public override GraphicsDevice Device { get; }
        public override GraphicsImageDescriptor Descriptor { get; }
        public Image Handle { get; private set; }
        public DeviceMemory Memory { get; private set; }

        private void CreateImage()
        {
            ImageCreateInfo createInfo = new()
            {
                SType = StructureType.ImageCreateInfo,
                ImageType = ImageType.Type2D,
                Format = Format.R8G8B8A8Unorm,
                Extent = new Extent3D(Descriptor.Width, Descriptor.Height, 1),
                MipLevels = Descriptor.MipLevels,
                ArrayLayers = 1,
                Samples = SampleCountFlags.Count1Bit,
                Tiling = ImageTiling.Optimal,
                Usage = ImageUsageFlags.SampledBit | ImageUsageFlags.TransferDstBit,
                SharingMode = SharingMode.Exclusive,
                InitialLayout = ImageLayout.Undefined
            };

            if (vkApi.CreateImage(vkDevice, ref createInfo, null, out Image image) != Result.Success)
                throw new InvalidOperationException("Failed to create Vulkan image.");

            Handle = image;
            vkApi.GetImageMemoryRequirements(vkDevice, Handle, out MemoryRequirements requirements);
            MemoryAllocateInfo allocation = new()
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = requirements.Size,
                MemoryTypeIndex = FindMemoryType(requirements.MemoryTypeBits, MemoryPropertyFlags.DeviceLocalBit)
            };

            if (vkApi.AllocateMemory(vkDevice, ref allocation, null, out DeviceMemory memory) != Result.Success)
                throw new InvalidOperationException("Failed to allocate Vulkan image memory.");

            Memory = memory;
            if (vkApi.BindImageMemory(vkDevice, Handle, Memory, 0) != Result.Success)
                throw new InvalidOperationException("Failed to bind Vulkan image memory.");
        }

        private void Upload(ReadOnlySpan<byte> data)
        {
            if (data.IsEmpty)
                return;

            if (Device is not VulkanGraphicsDevice graphicsDevice)
                throw new InvalidOperationException("Vulkan image upload requires a Vulkan graphics device.");

            using VulkanBuffer stagingBuffer = new(
                graphicsDevice,
                vkApi,
                vkDevice,
                physicalDevice,
                new GraphicsBufferDescriptor((ulong)data.Length, GraphicsBufferKind.Staging),
                data,
                logger);

            CommandBuffer commandBuffer = BeginUploadCommand(graphicsDevice.CommandPool.Handle);
            try
            {
                ImageMemoryBarrier toTransfer = new()
                {
                    SType = StructureType.ImageMemoryBarrier,
                    OldLayout = ImageLayout.Undefined,
                    NewLayout = ImageLayout.TransferDstOptimal,
                    SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    Image = Handle,
                    SubresourceRange = new ImageSubresourceRange(ImageAspectFlags.ColorBit, 0, Descriptor.MipLevels, 0, 1),
                    SrcAccessMask = 0,
                    DstAccessMask = AccessFlags.TransferWriteBit
                };
                vkApi.CmdPipelineBarrier(commandBuffer, PipelineStageFlags.TopOfPipeBit, PipelineStageFlags.TransferBit, 0, 0, null, 0, null, 1, &toTransfer);

                BufferImageCopy copy = new()
                {
                    ImageSubresource = new ImageSubresourceLayers(ImageAspectFlags.ColorBit, 0, 0, 1),
                    ImageExtent = new Extent3D(Descriptor.Width, Descriptor.Height, 1)
                };
                vkApi.CmdCopyBufferToImage(commandBuffer, stagingBuffer.Handle, Handle, ImageLayout.TransferDstOptimal, 1, &copy);

                ImageMemoryBarrier toShaderRead = toTransfer;
                toShaderRead.OldLayout = ImageLayout.TransferDstOptimal;
                toShaderRead.NewLayout = ImageLayout.ShaderReadOnlyOptimal;
                toShaderRead.SrcAccessMask = AccessFlags.TransferWriteBit;
                toShaderRead.DstAccessMask = AccessFlags.ShaderReadBit;
                vkApi.CmdPipelineBarrier(commandBuffer, PipelineStageFlags.TransferBit, PipelineStageFlags.FragmentShaderBit, 0, 0, null, 0, null, 1, &toShaderRead);

                EndUploadCommand(graphicsDevice, commandBuffer);
            }
            finally
            {
                vkApi.FreeCommandBuffers(vkDevice, graphicsDevice.CommandPool.Handle, 1, &commandBuffer);
            }
        }

        private CommandBuffer BeginUploadCommand(CommandPool commandPool)
        {
            CommandBufferAllocateInfo allocation = new()
            {
                SType = StructureType.CommandBufferAllocateInfo,
                CommandPool = commandPool,
                Level = CommandBufferLevel.Primary,
                CommandBufferCount = 1
            };
            if (vkApi.AllocateCommandBuffers(vkDevice, ref allocation, out CommandBuffer commandBuffer) != Result.Success)
                throw new InvalidOperationException("Failed to allocate image upload command buffer.");

            CommandBufferBeginInfo begin = new()
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };
            if (vkApi.BeginCommandBuffer(commandBuffer, ref begin) != Result.Success)
                throw new InvalidOperationException("Failed to begin image upload command buffer.");
            return commandBuffer;
        }

        private void EndUploadCommand(VulkanGraphicsDevice graphicsDevice, CommandBuffer commandBuffer)
        {
            if (vkApi.EndCommandBuffer(commandBuffer) != Result.Success)
                throw new InvalidOperationException("Failed to end image upload command buffer.");

            SubmitInfo submit = new()
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers = &commandBuffer
            };
            if (vkApi.QueueSubmit(graphicsDevice.NativeDevice.GraphicsQueue, 1, &submit, default) != Result.Success)
                throw new InvalidOperationException("Failed to submit image upload command buffer.");
            vkApi.QueueWaitIdle(graphicsDevice.NativeDevice.GraphicsQueue);
        }

        private uint FindMemoryType(uint typeFilter, MemoryPropertyFlags properties)
        {
            vkApi.GetPhysicalDeviceMemoryProperties(physicalDevice, out PhysicalDeviceMemoryProperties propertiesInfo);
            for (uint index = 0; index < propertiesInfo.MemoryTypeCount; index++)
            {
                bool supported = (typeFilter & (1u << (int)index)) != 0;
                bool matches = (propertiesInfo.MemoryTypes[(int)index].PropertyFlags & properties) == properties;
                if (supported && matches)
                    return index;
            }
            throw new InvalidOperationException("No suitable Vulkan image memory type found.");
        }

        public override void Dispose()
        {
            if (isDisposed)
                return;
            if (Memory.Handle != 0)
                vkApi.FreeMemory(vkDevice, Memory, null);
            if (Handle.Handle != 0)
                vkApi.DestroyImage(vkDevice, Handle, null);
            isDisposed = true;
        }
    }
}
