using Silk.NET.Vulkan;

using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Graphics.Integration.Vulkan.VkResource.VkImage
{
    internal sealed unsafe class VulkanSampler : GraphicsSampler
    {
        private readonly Vk _vkApi;
        private readonly VkDeviceHandle _vkDevice;
        private bool _isDisposed;

        public VulkanSampler(GraphicsDevice device, Vk vkApi, VkDeviceHandle vkDevice, GraphicsSamplerDescriptor descriptor)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
            this._vkApi = vkApi;
            this._vkDevice = vkDevice;
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));

            if (descriptor.MaxAnisotropy > 1f)
            {
                if (!device.Capabilities.Features.SamplerAnisotropy)
                    throw new NotSupportedException(
                        "Sampler anisotropy was requested but is not enabled on the graphics device.");

                if (descriptor.MaxAnisotropy > device.Capabilities.Limits.MaxSamplerAnisotropy)
                    throw new ArgumentOutOfRangeException(
                        nameof(descriptor),
                        $"Requested anisotropy {descriptor.MaxAnisotropy} exceeds the device limit " +
                        $"{device.Capabilities.Limits.MaxSamplerAnisotropy}.");
            }

            SamplerCreateInfo createInfo = new()
            {
                SType = StructureType.SamplerCreateInfo,
                MagFilter = ToVulkanFilter(descriptor.Filter),
                MinFilter = ToVulkanFilter(descriptor.Filter),
                AddressModeU = SamplerAddressMode.Repeat,
                AddressModeV = SamplerAddressMode.Repeat,
                AddressModeW = SamplerAddressMode.Repeat,
                MipmapMode = descriptor.Filter == TKingEngine.API.Module.Texture.TextureFilter.Linear
                    ? SamplerMipmapMode.Linear
                    : SamplerMipmapMode.Nearest,
                MinLod = 0,
                MaxLod = float.MaxValue,
                AnisotropyEnable = descriptor.MaxAnisotropy > 1f,
                MaxAnisotropy = descriptor.MaxAnisotropy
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
            if (_isDisposed)
                return;
            if (Handle.Handle != 0)
                _vkApi.DestroySampler(_vkDevice, Handle, null);
            _isDisposed = true;
        }
    }
}
