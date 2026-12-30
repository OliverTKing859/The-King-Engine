using Silk.NET.Vulkan;

using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkImage
{
    internal sealed unsafe class VulkanImageView : GraphicsImageView
    {
        private readonly Vk             _vkApi;
        private readonly VkDeviceHandle _vkDevice;
        private          bool           _isDisposed;

        public override GraphicsImage Image { get; }
        public override GraphicsImageViewDescriptor Descriptor { get; }
        public ImageView Handle { get; private set; }

        public VulkanImageView(
            GraphicsDevice              device,
            Vk                          vkApi,
            VkDeviceHandle              vkDevice,
            GraphicsImage               image,
            GraphicsImageViewDescriptor descriptor
            )
        {
            ArgumentNullException.ThrowIfNull(device);
            this._vkApi    = vkApi;
            this._vkDevice = vkDevice;
            ArgumentNullException.ThrowIfNull(image);
            ArgumentNullException.ThrowIfNull(descriptor);

            if (image is not VulkanImage vkImage)
                throw new InvalidOperationException(
                    "VulkanImageView: image must be a VulkanImage."
                    );

            Image      = vkImage;
            Descriptor = descriptor;

            // The view format is derived from the image descriptor, never declared independently.
            ImageViewCreateInfo createInfo = new()
            {
                SType = StructureType.ImageViewCreateInfo,
                Image = vkImage.Handle,
                ViewType = ImageViewType.Type2D,
                Format = VulkanImage.ToVulkanFormat(vkImage.Descriptor.Format),
                SubresourceRange = new ImageSubresourceRange(
                    ImageAspectFlags.ColorBit,
                    0,
                    vkImage.Descriptor.MipLevels,
                    0,
                    1
                    )
            };
            if (vkApi.CreateImageView(
                vkDevice,
                ref createInfo,
                null,
                out ImageView handle
                ) != Result.Success)
                throw new InvalidOperationException(
                    "Failed to create Vulkan image view."
                    );

            Handle = handle;
        }

        public override void Dispose()
        {
            if (_isDisposed)
                return;

            if (Handle.Handle != 0)
                _vkApi.DestroyImageView(
                    _vkDevice,
                    Handle,
                    null
                    );
            _isDisposed = true;
        }
    }
}
