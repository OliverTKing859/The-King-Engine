using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkSurface;

using TKingEngine.Neutral.Graphics.Presentation;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan
{
    internal sealed class VulkanSurfaceResource : GraphicsSurface
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly VulkanSurface _nativeSurface;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanSurface NativeSurface => _nativeSurface;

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

            _nativeSurface = new VulkanSurface(
                vkApi,
                instance,
                description.NativeTarget,
                logger
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SURFACE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Dispose()
            => _nativeSurface.Dispose();
    }
}
