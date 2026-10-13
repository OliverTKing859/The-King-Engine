using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Integration.Vulkan.VkSurface;

namespace TKingEngine.Graphics.Integration.Vulkan
{
    internal sealed class VulkanSurfaceResource : GraphicsSurface
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly VulkanSurface nativeSurface;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanSurface NativeSurface => nativeSurface;

        public override PresentationDescription Description { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanSurfaceResource(
            Vk                      vkApi,
            Instance                instance,
            PresentationDescription description,
            ILogger                 logger
            )
        {
            Description   = description;

            nativeSurface = new VulkanSurface(
                vkApi,
                instance,
                description.NativeHandle,
                logger
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SURFACE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Dispose()
            => nativeSurface.Dispose();
    }
}
