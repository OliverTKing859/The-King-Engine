using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Core.Frame;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Window.Handle;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCore;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan
{
    /// <summary>
    ///     Vulkan implementation of <see cref="IRendererBackend"/>.
    ///     Bridges the engine-agnostic backend contract to the Vulkan subsystem
    ///     encapsulated by <see cref="VulkanCoreContext"/>.
    /// </summary>
    /// <remarks>
    ///     All Vulkan construction and frame execution is delegated to
    ///     <see cref="VulkanCoreContext"/>.  This class owns only the lifecycle
    ///     transition (Initialize / RenderFrame / Resize / Shutdown / Dispose).
    ///
    ///     Layer: TKingEngine.Infrastructure (Vulkan integration seam)
    /// </remarks>
    public class VulkanBackend : IRendererBackend
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Construction-time context — stored for deferred VulkanCoreContext creation
        private readonly INativeWindowHandle nativeWindowHandle;
        private readonly IEventBus           eventBus;
        private readonly ILogger             logger;

        // ═══ Created during Initialize() — null before that point
        private VulkanCoreContext? vkCoreContext;

        // ══════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ══════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Stores construction-time context. No GPU resources are allocated here.
        ///     Call <see cref="Initialize"/> to build the Vulkan subsystem.
        /// </summary>
        public VulkanBackend(
            INativeWindowHandle nativeWindowHandle,
            IEventBus           eventBus,
            ILogger             logger
        )
        {
            this.nativeWindowHandle = nativeWindowHandle;
            this.eventBus           = eventBus;
            this.logger             = logger;
        }

        // ══════════════════════════════════════════════════════════════════
        // RENDERER BACKEND
        // ══════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize()
        {
            vkCoreContext =
                new VulkanCoreContext(
                logger,
                nativeWindowHandle,
                eventBus
            );
        }

        /// <inheritdoc />
        public void RenderFrame(FrameContext frameContext)
        {
            vkCoreContext!.Render(frameContext);
        }

        public void Resize()
        {
            vkCoreContext?.RecreateSwapchain();
        }

        public void Shutdown()
        {
            vkCoreContext?.Dispose();
            vkCoreContext = null;
        }

        // ══════════════════════════════════════════════════════════════════
        // DISPOSE
        // ══════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            Shutdown();
        }
    }
}
