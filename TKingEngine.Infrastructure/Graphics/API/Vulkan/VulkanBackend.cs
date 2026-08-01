using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Core.Frame;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan
{
    /// <summary>
    ///     🛠️ Concrete <b>Vulkan implementation</b> of <see cref="IRendererBackend"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as a bridge between the engine-agnostic rendering backend contract and the concrete
    ///         Vulkan system managed by <see cref="VulkanContext"/>.
    ///     </para>
    ///     <para>
    ///         Delegates all underlying Vulkan initialization, pipeline recording, and frame presentation tasks,
    ///         owning exclusively high-level lifecycle transitions.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IRendererBackend"/>
    ///         <seealso cref="VulkanContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class VulkanBackend : IRendererBackend
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 <i>Native OS window handle for surface construction.</i></summary>
        private readonly INativeWindowHandle nativeWindowHandle;
        /// <summary>🎆 <i>Event bus for engine interaction and lifecycle notifications.</i></summary>
        private readonly IEventBus           eventBus;
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly ILogger             logger;

        /// <summary>🌋 <i>Encapsulated Vulkan runtime orchestration context instance.</i></summary>
        private VulkanContext? vkCoreContext;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Stores construction-time window, event, and logging dependencies without allocating GPU resources.
        /// </summary>
        /// <remarks>
        ///     Actual GPU initialization is deferred until <see cref="Initialize"/> is invoked by the engine lifecycle.
        /// </remarks>
        /// <param name="nativeWindowHandle">🪟 <i>Native window handle instance.</i></param>
        /// <param name="eventBus">🎆 <i>Global engine event bus instance.</i></param>
        /// <param name="logger">🖨️ <i>Logging interface instance.</i></param>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDERER BACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Initializes the backend by constructing the underlying <see cref="VulkanContext"/> and allocating GPU objects.
        /// </summary>
        public void Initialize()
        {
            vkCoreContext =
                new VulkanContext(
                logger,
                nativeWindowHandle,
                eventBus
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄️ Renders a single frame through the underlying Vulkan context.
        /// </summary>
        /// <param name="frameContext">⌛ <i>Engine frame context containing timing info.</i></param>
        public void RenderFrame(FrameContext frameContext)
        {
            vkCoreContext!.Render(frameContext);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⛓️ Triggers swapchain recreation on target window resize.
        /// </summary>
        public void Resize()
        {
            vkCoreContext?.RecreateSwapchain();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Shuts down the Vulkan rendering subsystem and disposes underlying GPU resources.
        /// </summary>
        public void Shutdown()
        {
            vkCoreContext?.Dispose();
            vkCoreContext = null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases resources held by the backend by executing <see cref="Shutdown"/>.
        /// </summary>
        public void Dispose()
        {
            Shutdown();
        }
    }
}
