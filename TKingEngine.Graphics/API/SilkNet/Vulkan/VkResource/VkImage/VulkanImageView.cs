using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkImage
{
    internal sealed unsafe class VulkanImageView : GraphicsImageView
    {
        private readonly Vk vkApi;
        private readonly VkDeviceHandle vkDevice;
        private bool isDisposed;

        public VulkanImageView(GraphicsDevice device, Vk vkApi, VkDeviceHandle vkDevice, GraphicsImageViewDescriptor descriptor)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
            this.vkApi = vkApi;
            this.vkDevice = vkDevice;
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
            if (isDisposed)
                return;
            if (Handle.Handle != 0)
                vkApi.DestroyImageView(vkDevice, Handle, null);
            isDisposed = true;
        }
    }
}
