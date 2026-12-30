using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkMemory;

using TKingEngine.Neutral.Graphics.Image;

using VkDeviceHandle = Silk.NET.Vulkan.Device;
using VkImageHandle = Silk.NET.Vulkan.Image;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkImage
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
        private readonly PhysicalDevice        _physicalDevice;
        private readonly VkDeviceHandle        _vkDevice;
        private readonly VulkanMemoryAllocator _allocator;
        private readonly ILogger               _logger;
        private          VulkanSuballocation   _suballocation;
        private          bool                  _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsImageDescriptor Descriptor { get; }

        /// <summary>Native Vulkan image handle.</summary>
        public VkImageHandle Handle { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Allocates the GPU image without uploading any data.</summary>
        public VulkanImage(
            Vk                      vkApi,
            PhysicalDevice          physicalDevice,
            VkDeviceHandle          vkDevice,
            VulkanMemoryAllocator   allocator,
            GraphicsImageDescriptor descriptor,
            ILogger                 logger
            )
        {
            _vkApi          = vkApi;
            _physicalDevice = physicalDevice;
            _vkDevice       = vkDevice;
            _allocator      = allocator;
            _logger         = logger ?? throw new ArgumentNullException(nameof(logger));

            ArgumentNullException.ThrowIfNull(descriptor);
            if (!descriptor.IsValid)
                throw new ArgumentException(
                    "Graphics image descriptor is invalid.",
                    nameof(descriptor)
                    );

            Descriptor = descriptor;
            Allocate();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FORMAT CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Translates the neutral image format into the native Vulkan format.
        ///     This is the single mapping point for image and image-view creation; unsupported
        ///     formats are rejected instead of being substituted by a default format.
        /// </summary>
        internal static Format ToVulkanFormat(GraphicsImageFormat format)
            => format switch
            {
                GraphicsImageFormat.Rgba8Unorm => Format.R8G8B8A8Unorm,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(format), format, "Unsupported graphics image format for Vulkan."
                    )
            };

        internal void ValidateMipGenerationSupport()
        {
            Format nativeFormat = ToVulkanFormat(Descriptor.Format);
            _vkApi.GetPhysicalDeviceFormatProperties(
                _physicalDevice,
                nativeFormat,
                out FormatProperties properties
                );

            FormatFeatureFlags required =
                FormatFeatureFlags.BlitSrcBit
                | FormatFeatureFlags.BlitDstBit
                | FormatFeatureFlags.SampledImageFilterLinearBit;

            if ((properties.OptimalTilingFeatures & required) != required)
                throw new NotSupportedException(
                    $"Vulkan image format {nativeFormat} does not support filtered mipmap generation."
                    );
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
                _vkApi.DestroyImage(
                    _vkDevice,
                    Handle,
                    null
                    );
                Handle = default;
            }

            _allocator.Free(in _suballocation);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        private void Allocate()
        {
            ImageCreateInfo createInfo = new()
            {
                SType         = StructureType.ImageCreateInfo,
                ImageType     = ImageType.Type2D,
                Format        = ToVulkanFormat(Descriptor.Format),
                Extent        = new Extent3D(
                    Descriptor.Width,
                    Descriptor.Height,
                    1
                    ),
                MipLevels     = Descriptor.MipLevels,
                ArrayLayers   = 1,
                Samples       = SampleCountFlags.Count1Bit,
                Tiling        = ImageTiling.Optimal,
                Usage         = ImageUsageFlags.SampledBit
                                | ImageUsageFlags.TransferSrcBit
                                | ImageUsageFlags.TransferDstBit,
                SharingMode   = SharingMode.Exclusive,
                InitialLayout = ImageLayout.Undefined
            };

            if (_vkApi.CreateImage(
                _vkDevice,
                ref createInfo,
                null,
                out VkImageHandle image
                ) != Result.Success)
                throw new InvalidOperationException(
                    "VulkanImage: Failed to create Vulkan image."
                    );

            Handle = image;

            _vkApi.GetImageMemoryRequirements(
                _vkDevice,
                Handle,
                out MemoryRequirements requirements
                );

            _suballocation = _allocator.Allocate(
                in requirements,
                MemoryPropertyFlags.DeviceLocalBit
                );

            if (_vkApi.BindImageMemory(
                    _vkDevice, Handle, _suballocation.Memory, _suballocation.Offset
                    ) != Result.Success)
                throw new InvalidOperationException(
                    "VulkanImage: Failed to bind image memory."
                    );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MEMORY HELPERS (kept for diagnostic access)
        // ════════════════════════════════════════════════════════════════════════════════
        private uint FindMemoryType(uint typeFilter, MemoryPropertyFlags properties)
        {
            // Delegated to the allocator; this method is unused after the refactor
            // but retained to avoid breaking any future diagnostic tooling.
            throw new NotSupportedException(
                "VulkanImage: Use VulkanMemoryAllocator for memory type selection."
                );
        }
    }
}
