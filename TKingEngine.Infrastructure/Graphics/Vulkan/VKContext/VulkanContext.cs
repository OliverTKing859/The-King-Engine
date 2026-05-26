using Silk.NET.Vulkan;

using TKingEngine.Infrastructure.Graphics.Vulkan.VKInstance;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VKContext
{
    public sealed class VulkanContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        public Vk Api { get; }
        public VulkanInstance Instance { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUKTOR
        // ════════════════════════════════════════════════════════════
        public VulkanContext()
        {
            Api = Vk.GetApi();

            Instance = new VulkanInstance(Api);
        }
    }
}
