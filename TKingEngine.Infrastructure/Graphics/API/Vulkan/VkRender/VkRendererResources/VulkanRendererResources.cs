using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandBuffer;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandPool;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandRecorder;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDevice.VkDeviceContext;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDevice.VkPhysicalLogicalDevice;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipeline.VkGraphicsPipeline;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkScene;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSurface;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VKSwapchain.VkSwapchainManager;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronization;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRender.VkRendererResources
{
    /// <summary>
    ///     🧱 Central dependency container aggregating references to core
    ///     <b>Vulkan renderer subsystems</b>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 <see cref="VulkanRendererResources"/> provides a single access point
    ///         for passing initialized Vulkan backend components into renderer systems.
    ///         The class does not own or dispose native Vulkan resources:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description><b>API Context:</b> Vulkan instance, loader access, and debug infrastructure.</description>
    ///             </item>
    ///             <item>
    ///                 <description><b>Surface:</b> Native window presentation surface integration.</description>
    ///             </item>
    ///             <item>
    ///                 <description><b>Device Execution:</b> Physical device selection, logical device operations, and queue management.</description>
    ///             </item>
    ///             <item>
    ///                 <description><b>Swapchain &amp; Pipeline:</b> Frame presentation resources and graphics pipeline state.</description>
    ///             </item>
    ///             <item>
    ///                 <description><b>Command Processing:</b> Pools, primary buffers, and command recording services.</description>
    ///             </item>
    ///             <item>
    ///                 <description><b>Synchronization &amp; Scene:</b> Fences, semaphores, and active renderable scene state.</description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanDeviceContext"/>
    ///         <seealso cref="VulkanSurface"/>
    ///         <seealso cref="VulkanPhysicalLogicalDevice"/>
    ///         <seealso cref="VulkanSwapchainManager"/>
    ///         <seealso cref="VulkanCommandPool"/>
    ///         <seealso cref="VulkanCommandBuffer"/>
    ///         <seealso cref="VulkanCommandRecorder"/>
    ///         <seealso cref="VulkanSynchronization"/>
    ///         <seealso cref="VulkanGraphicsPipeline"/>
    ///         <seealso cref="VulkanScene"/>
    ///     </para>
    /// </remarks>
    internal sealed class VulkanRendererResources
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📒 <i>Vulkan API context holding the instance and debug messenger infrastructure.</i></summary>
        public VulkanDeviceContext         VKContext          { get; }
        /// <summary>🪞 <i>Vulkan presentation surface bound to the native OS window.</i></summary>
        public VulkanSurface               VKSurface          { get; }
        /// <summary>🔌 <i>Vulkan device context containing physical device services and logical device queues.</i></summary>
        public VulkanPhysicalLogicalDevice VKDevice           { get; }
        /// <summary>⛓️ <i>Swapchain manager handling presentation images, image views, and framebuffers.</i></summary>
        public VulkanSwapchainManager      VKSwapchain        { get; }
        /// <summary>💾 <i>Command pool managing memory allocations for Vulkan command buffers.</i></summary>
        public VulkanCommandPool           VKCommandPool      { get; }
        /// <summary>📦 <i>Primary command buffer instance used for recording rendering passes.</i></summary>
        public VulkanCommandBuffer         VKCommandBuffer    { get; }
        /// <summary>📹 <i>Command recorder service providing high-level Vulkan render command recording.</i></summary>
        public VulkanCommandRecorder       VKCommandRecorder  { get; }
        /// <summary>🔄️ <i>Synchronization primitives coordinating frame execution between CPU and GPU.</i></summary>
        public VulkanSynchronization       VKSynchronization  { get; }
        /// <summary>🐍 <i>Graphics pipeline state and layout used during geometry rendering.</i></summary>
        public VulkanGraphicsPipeline      VKGraphicsPipeline { get; }
        /// <summary>🌄 <i>Renderable scene data and geometry resources consumed by the renderer.</i></summary>
        public VulkanScene                 VKScene            { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanRendererResources"/> class
        ///     with all required Vulkan subsystem dependencies.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This constructor acts as the central assembly point for the renderer backend,
        ///         storing references to essential Vulkan execution contexts and infrastructure objects.
        ///     </para>
        /// </remarks>
        /// <param name="vkContext">📒 <i>Vulkan API entry point, instance, and debug messenger context.</i></param>
        /// <param name="vkSurface">🪞 <i>Vulkan surface used for OS window integration and presentation.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical and physical device container managing GPU hardware queues.</i></param>
        /// <param name="vkSwapchain">⛓️ <i>Swapchain manager governing render targets and presentation images.</i></param>
        /// <param name="vkCommandPool">💾 <i>Command pool allocator for generating command buffers.</i></param>
        /// <param name="vkCommandBuffer">📦 <i>Primary Vulkan command buffer wrapper for draw calls.</i></param>
        /// <param name="vkCommandRecorder">📹 <i>Command recorder service driving render command generation.</i></param>
        /// <param name="vkSynchronization">🔄️ <i>Synchronization primitives ensuring CPU-GPU frame alignment.</i></param>
        /// <param name="vkGraphicsPipeline">🐍 <i>Compiled graphics pipeline state object and pipeline layout.</i></param>
        /// <param name="vkScene">🌄 <i>Renderable scene container providing geometry and mesh resources.</i></param>
        public VulkanRendererResources(
            VulkanDeviceContext         vkContext,
            VulkanSurface               vkSurface,
            VulkanPhysicalLogicalDevice vkDevice,
            VulkanSwapchainManager      vkSwapchain,
            VulkanCommandPool           vkCommandPool,
            VulkanCommandBuffer         vkCommandBuffer,
            VulkanCommandRecorder       vkCommandRecorder,
            VulkanSynchronization       vkSynchronization,
            VulkanGraphicsPipeline      vkGraphicsPipeline,
            VulkanScene                 vkScene
            )
        {
            VKContext          = vkContext;
            VKSurface          = vkSurface;
            VKDevice           = vkDevice;
            VKCommandPool      = vkCommandPool;
            VKSwapchain        = vkSwapchain;
            VKCommandBuffer    = vkCommandBuffer;
            VKCommandRecorder  = vkCommandRecorder;
            VKSynchronization  = vkSynchronization;
            VKGraphicsPipeline = vkGraphicsPipeline;
            VKScene            = vkScene;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ Future:
        // ═══ DescriptorSetLayout
        // ═══ DescriptorPool
        // ═══ DescriptorSets
        // ═══ Texture resources
        // ═══ Uniform buffers
        // ═══ Material system
        // ════════════════════════════════════════════════════════════════════════════════
    }
}
