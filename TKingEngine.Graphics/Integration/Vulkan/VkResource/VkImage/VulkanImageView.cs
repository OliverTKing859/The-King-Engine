using Silk.NET.Vulkan;

using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Graphics.Integration.Vulkan.VkResource.VkImage
{
    internal sealed unsafe class VulkanImageView : GraphicsImageView
    {
        private readonly Vk _vkApi;
        private readonly VkDeviceHandle _vkDevice;
        private bool _isDisposed;

        public VulkanImageView(GraphicsDevice device, Vk vkApi, VkDeviceHandle vkDevice, GraphicsImageViewDescriptor descriptor)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
            this._vkApi = vkApi;
            this._vkDevice = vkDevice;
            ArgumentNullException.ThrowIfNull(descriptor);
            Image = descriptor.Image ?? throw new ArgumentNullException(nameof(descriptor.Image));
            Descriptor = descriptor;

            ImageViewCreateInfo createInfo = new()
            {
                SType = StructureType.ImageViewCreateInfo,
                Image = ((VulkanImage)Image).Handle,
                ViewType = ImageViewType.Type2D,
                Format = Format.R8G8B8A8Unorm,
                SubresourceRange = new ImageSubresourceRange(ImageAspectFlags.ColorBit, 0, Image.Descriptor.MipLevels, 0, 1)
            };
            if (vkApi.CreateImageView(vkDevice, ref createInfo, null, out ImageView handle) != Result.Success)
                throw new InvalidOperationException("Failed to create Vulkan image view.");
            Handle = handle;
        }

        public override GraphicsDevice Device { get; }
        public override GraphicsImage Image { get; }
        public override GraphicsImageViewDescriptor Descriptor { get; }
        public ImageView Handle { get; private set; }

        public override void Dispose()
        {
            if (_isDisposed)
                return;
            if (Handle.Handle != 0)
                _vkApi.DestroyImageView(_vkDevice, Handle, null);
            _isDisposed = true;
        }
    }
}
