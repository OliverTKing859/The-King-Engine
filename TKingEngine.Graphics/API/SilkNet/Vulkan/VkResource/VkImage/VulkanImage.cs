using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;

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
            ArgumentNullException.ThrowIfNull(descriptor);
            ArgumentNullException.ThrowIfNull(logger);
            if (!descriptor.IsValid)
                throw new ArgumentException("Graphics image descriptor is invalid.", nameof(descriptor));

            Descriptor = descriptor;
            CreateImage();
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
