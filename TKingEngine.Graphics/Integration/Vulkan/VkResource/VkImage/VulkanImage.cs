using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Integration.Vulkan.VkMemory;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Graphics.Integration.Vulkan.VkResource.VkImage
{
    /// <summary>
    ///     Vulkan implementation of the backend-neutral <see cref="GraphicsImage"/> contract.
    /// </summary>
    /// <remarks>
    ///     Memory is suballocated from <see cref="VulkanMemoryAllocator"/>.
    ///     Data upload is decoupled from allocation and is handled externally via
    ///     <see cref="Transfer.GraphicsTransferBatch"/>, which records the staging copy and
    ///     image layout transitions without blocking the graphics queue per image.
    /// </remarks>
    internal sealed unsafe class VulkanImage : GraphicsImage
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Vk                    _vkApi;
        private readonly VkDeviceHandle        _vkDevice;
        private readonly VulkanMemoryAllocator _allocator;
        private readonly ILogger               _logger;
        private          VulkanSuballocation   _suballocation;
        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Allocates the GPU image without uploading any data.</summary>
        public VulkanImage(
            GraphicsDevice          device,
            Vk                      vkApi,
            VkDeviceHandle          vkDevice,
            VulkanMemoryAllocator   allocator,
            GraphicsImageDescriptor descriptor,
            ILogger                 logger)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
            _vkApi     = vkApi;
            _vkDevice  = vkDevice;
            _allocator = allocator;
            _logger    = logger ?? throw new ArgumentNullException(nameof(logger));

            ArgumentNullException.ThrowIfNull(descriptor);
            if (!descriptor.IsValid)
                throw new ArgumentException("Graphics image descriptor is invalid.", nameof(descriptor));

            Descriptor = descriptor;
            Allocate();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsDevice          Device     { get; }
        public override GraphicsImageDescriptor Descriptor { get; }

        /// <summary>Native Vulkan image handle.</summary>
        public Image Handle { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        private void Allocate()
        {
            ImageCreateInfo createInfo = new()
            {
                SType         = StructureType.ImageCreateInfo,
                ImageType     = ImageType.Type2D,
                Format        = Format.R8G8B8A8Unorm,
                Extent        = new Extent3D(Descriptor.Width, Descriptor.Height, 1),
                MipLevels     = Descriptor.MipLevels,
                ArrayLayers   = 1,
                Samples       = SampleCountFlags.Count1Bit,
                Tiling        = ImageTiling.Optimal,
                Usage         = ImageUsageFlags.SampledBit | ImageUsageFlags.TransferDstBit,
                SharingMode   = SharingMode.Exclusive,
                InitialLayout = ImageLayout.Undefined
            };

            if (_vkApi.CreateImage(_vkDevice, ref createInfo, null, out Image image) != Result.Success)
                throw new InvalidOperationException("VulkanImage: Failed to create Vulkan image.");

            Handle = image;

            _vkApi.GetImageMemoryRequirements(_vkDevice, Handle, out MemoryRequirements requirements);

            _suballocation = _allocator.Allocate(
                in requirements,
                MemoryPropertyFlags.DeviceLocalBit);

            if (_vkApi.BindImageMemory(
                    _vkDevice, Handle, _suballocation.Memory, _suballocation.Offset) != Result.Success)
                throw new InvalidOperationException("VulkanImage: Failed to bind image memory.");
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MEMORY HELPERS (kept for diagnostic access)
        // ════════════════════════════════════════════════════════════════════════════════
        private uint FindMemoryType(uint typeFilter, MemoryPropertyFlags properties)
        {
            // Delegated to the allocator; this method is unused after the refactor
            // but retained to avoid breaking any future diagnostic tooling.
            throw new NotSupportedException(
                "VulkanImage: Use VulkanMemoryAllocator for memory type selection.");
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            if (Handle.Handle != 0)
            {
                _vkApi.DestroyImage(_vkDevice, Handle, null);
                Handle = default;
            }

            _allocator.Free(in _suballocation);
        }
    }
}
