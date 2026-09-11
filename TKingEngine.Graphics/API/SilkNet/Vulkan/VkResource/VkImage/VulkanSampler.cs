using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkImage
{
    internal sealed unsafe class VulkanSampler : GraphicsSampler
    {
        private readonly Vk vkApi;
        private readonly VkDeviceHandle vkDevice;
        private bool isDisposed;

        public VulkanSampler(GraphicsDevice device, Vk vkApi, VkDeviceHandle vkDevice, GraphicsSamplerDescriptor descriptor)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
            this.vkApi = vkApi;
            this.vkDevice = vkDevice;
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            SamplerCreateInfo createInfo = new()
            {
                SType = StructureType.SamplerCreateInfo,
                MagFilter = ToVulkanFilter(descriptor.Filter),
                MinFilter = ToVulkanFilter(descriptor.Filter),
                MipmapMode = SamplerMipmapMode.Linear,
                AddressModeU = SamplerAddressMode.Repeat,
                AddressModeV = SamplerAddressMode.Repeat,
                AddressModeW = SamplerAddressMode.Repeat,
                MaxLod = float.MaxValue
            };
            if (vkApi.CreateSampler(vkDevice, ref createInfo, null, out Sampler handle) != Result.Success)
                throw new InvalidOperationException("Failed to create Vulkan sampler.");
            Handle = handle;
        }

        private static Filter ToVulkanFilter(TKingEngine.API.Module.Texture.TextureFilter filter)
            => filter switch
            {
                TKingEngine.API.Module.Texture.TextureFilter.Nearest => Filter.Nearest,
                TKingEngine.API.Module.Texture.TextureFilter.Linear => Filter.Linear,
                _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, "Unsupported texture filter.")
            };

        public override GraphicsDevice Device { get; }
        public override GraphicsSamplerDescriptor Descriptor { get; }
        public Sampler Handle { get; private set; }

        public override void Dispose()
        {
            if (isDisposed)
                return;
            if (Handle.Handle != 0)
                vkApi.DestroySampler(vkDevice, Handle, null);
            isDisposed = true;
        }
    }
}
