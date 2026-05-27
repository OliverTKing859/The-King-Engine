using Silk.NET.Vulkan;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKDebug;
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

        public VulkanDebugMessenger DebugMessenger { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUKTOR
        // ════════════════════════════════════════════════════════════
        public VulkanContext(ILogger logger)
        {
            Api = Vk.GetApi();

            Instance = new VulkanInstance(Api);

            DebugMessenger = new VulkanDebugMessenger(
                Api,
                Instance.Handle,
                logger
            );
        }
    }
}
