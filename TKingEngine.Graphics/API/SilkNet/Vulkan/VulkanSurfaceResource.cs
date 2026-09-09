using Silk.NET.Vulkan;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkSurface;
using TKingEngine.API.Infrastructure.Logger;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan
{
    internal sealed class VulkanSurfaceResource : GraphicsSurface
    {
        private readonly VulkanSurface nativeSurface;

        public VulkanSurfaceResource(
            Vk vkApi,
            Instance instance,
            PresentationDescription description,
            ILogger logger)
        {
            Description = description;
            nativeSurface = new VulkanSurface(vkApi, instance, description.NativeHandle, logger);
        }

        public VulkanSurface NativeSurface => nativeSurface;

        public override PresentationDescription Description { get; }

        public override void Dispose()
            => nativeSurface.Dispose();
    }
}
