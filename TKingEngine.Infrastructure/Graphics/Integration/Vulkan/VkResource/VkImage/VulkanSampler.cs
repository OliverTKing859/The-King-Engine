using Silk.NET.Vulkan;

using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Sampler;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkImage
{
    internal sealed unsafe class VulkanSampler : GraphicsSampler
    {
        private readonly Vk             _vkApi;
        private readonly VkDeviceHandle _vkDevice;
        private          bool           _isDisposed;

        public override GraphicsSamplerDescriptor Descriptor { get; }
        public Sampler Handle { get; private set; }

        public VulkanSampler(
            GraphicsDevice            device,
            Vk                        vkApi,
            VkDeviceHandle            vkDevice,
            GraphicsSamplerDescriptor descriptor
            )
        {
            ArgumentNullException.ThrowIfNull(device);
            this._vkApi    = vkApi;
            this._vkDevice = vkDevice;
            Descriptor     = descriptor ?? throw new ArgumentNullException(nameof(descriptor));

            if (descriptor.MaxAnisotropy > 1f)
            {
                if (!device.Capabilities.Features.SamplerAnisotropy)
                    throw new NotSupportedException(
                        "Sampler anisotropy was requested but is not enabled on the graphics device."
                        );

                if (descriptor.MaxAnisotropy > device.Capabilities.Limits.MaxSamplerAnisotropy)
                    throw new ArgumentOutOfRangeException(
                        nameof(descriptor),
                        $"Requested anisotropy {descriptor.MaxAnisotropy} exceeds the device limit " +
                        $"{device.Capabilities.Limits.MaxSamplerAnisotropy}."
                        );
            }

            SamplerCreateInfo createInfo = new()
            {
                SType = StructureType.SamplerCreateInfo,
                MagFilter = ToVulkanFilter(descriptor.Settings.MagnificationFilter),
                MinFilter = ToVulkanFilter(descriptor.Settings.MinificationFilter),
                AddressModeU = ToVulkanAddressMode(descriptor.Settings.AddressU),
                AddressModeV = ToVulkanAddressMode(descriptor.Settings.AddressV),
                AddressModeW = ToVulkanAddressMode(descriptor.Settings.AddressW),
                MipmapMode = descriptor.Settings.MipmapFilter == TKingEngine.API.Module.Texture.TextureMipmapFilter.Linear
                    ? SamplerMipmapMode.Linear : SamplerMipmapMode.Nearest,
                MinLod = 0,
                MaxLod = descriptor.MaxMipLevel,
                AnisotropyEnable = descriptor.MaxAnisotropy > 1f,
                MaxAnisotropy = descriptor.MaxAnisotropy
            };
            if (vkApi.CreateSampler(
                vkDevice,
                ref createInfo,
                null,
                out Sampler handle
                ) != Result.Success)
                throw new InvalidOperationException(
                    "Failed to create Vulkan sampler."
                    );

            Handle = handle;
        }

        public override void Dispose()
        {
            if (_isDisposed)
                return;

            if (Handle.Handle != 0)
                _vkApi.DestroySampler(
                    _vkDevice,
                    Handle,
                    null
                    );
            _isDisposed = true;
        }

        private static Filter ToVulkanFilter(TKingEngine.API.Module.Texture.TextureFilter filter)
            => filter switch
            {
                TKingEngine.API.Module.Texture.TextureFilter.Nearest => Filter.Nearest,
                TKingEngine.API.Module.Texture.TextureFilter.Linear => Filter.Linear,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(filter),
                    filter,
                    "Unsupported texture filter."
                    )
            };

        private static SamplerAddressMode ToVulkanAddressMode(TKingEngine.API.Module.Texture.TextureAddressMode mode)
            => mode switch
            {
                TKingEngine.API.Module.Texture.TextureAddressMode.Repeat => SamplerAddressMode.Repeat,
                TKingEngine.API.Module.Texture.TextureAddressMode.MirroredRepeat => SamplerAddressMode.MirroredRepeat,
                TKingEngine.API.Module.Texture.TextureAddressMode.ClampToEdge => SamplerAddressMode.ClampToEdge,
                TKingEngine.API.Module.Texture.TextureAddressMode.ClampToBorder => SamplerAddressMode.ClampToBorder,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(mode),
                    mode,
                    "Unsupported texture address mode."
                    )
            };
    }
}
