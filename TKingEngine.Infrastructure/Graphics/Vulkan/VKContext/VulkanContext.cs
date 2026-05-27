using Silk.NET.Vulkan;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKDebug;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKInstance;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VKContext
{
    /// <summary>
    /// 
    /// </summary>
    public sealed class VulkanContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        public Vk Api { get; }
        /// <summary>
        /// 
        /// </summary>
        public VulkanInstance Instance { get; }

        /// <summary>
        /// 
        /// </summary>
        public VulkanDebugMessenger DebugMessenger { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUKTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        /// <param name="logger"></param>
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
