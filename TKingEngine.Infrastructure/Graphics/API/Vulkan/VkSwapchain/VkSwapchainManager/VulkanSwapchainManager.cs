using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;
using System.Threading;

using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Swapchain;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Event;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VKSwapchain.VkSwapchain;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VKSwapchain.VkSwapchainManager
{
    /// <summary>
    ///     🧠 Central manager responsible for orchestrating the complete Vulkan swapchain lifecycle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>VulkanSwapchainManager</b> owns the creation, deferred recreation, synchronization boundaries,
    ///         window resize conversion, and teardown of Vulkan swapchain resources.
    ///     </para>
    ///     <para>
    ///         Window resize events from the engine event bus are translated into thread-safe dirty flags,
    ///         deferring actual GPU resource allocation until <see cref="EnsureSwapchain"/> is invoked at a safe frame boundary.
    ///     </para>
    ///     <para>
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="EnsureSwapchain"/></term>
    ///                 <description>🔄 <i>Evaluates dirty state and safe frame execution before rendering.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnSwapchainInvalidated"/></term>
    ///                 <description>⛓️ <i>Flags deferred recreation and stores updated dimensions.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Flushes GPU queues and disposes of active swapchain resources.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IVulkanSwapchainInvalidationHandler"/>
    ///         <seealso cref="VulkanSwapchain"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanSwapchainManager :
        IVulkanSwapchainInvalidationHandler,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category for Vulkan operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging Context identifier for swapchain management.</i></summary>
        private static readonly string      LogContext  = "SwapchainManager";
        /// <summary>🎆 <i>Engine event bus for subscribing to window events.</i></summary>
        private readonly        IEventBus   eventBus;

        /// <summary>🛠️ <i>Global Silk.NET Vulkan API function loader reference.</i></summary>
        private readonly Vk       vkApi;
        /// <summary>🪢 <i>Vulkan instance handle owning the presentation surface.</i></summary>
        private readonly Instance vkInstance;

        /// <summary>📼 <i>Physical GPU handle used for capability queries.</i></summary>
        private readonly PhysicalDevice vkPhysicalDevice;
        /// <summary>🔌 <i>Logical Vulkan device handle used for swapchain creation.</i></summary>
        private readonly Device         vkDevice;

        /// <summary>🗃️ <i>VK_KHR_swapchain device extension wrapper.</i></summary>
        private readonly KhrSwapchain khrSwapchain;
        /// <summary>🗃️ <i>VK_KHR_surface instance extension wrapper for surface capability queries.</i></summary>
        private readonly KhrSurface   khrSurface;
        /// <summary>🪞 <i>Target presentation window surface handle.</i></summary>
        private readonly SurfaceKHR   vkSurface;

        /// <summary>🚦 <i>Queue family index used for graphics command submission.</i></summary>
        private readonly uint graphicsFamily;
        /// <summary>🚦 <i>Queue family index used for presentation to the display surface.</i></summary>
        private readonly uint presentFamily;

        /// <summary>⛓️ <i>Currently managed active Vulkan swapchain resource.</i></summary>
        private VulkanSwapchain? swapchain;

        /// <summary>🚩 <i>Atomic dirty-flag state marking pending swapchain recreation (1 = dirty, 0 = clean).</i></summary>
        private int  swapchainDirty;

        /// <summary>📋 <i>Pending target framebuffer width in pixels.</i></summary>
        private uint pendingWidth;
        /// <summary>📋 <i>Pending target framebuffer height in pixels.</i></summary>
        private uint pendingHeight;

        /// <summary>🔽 <i>Disposal guard state indicating whether this instance has been cleaned up.</i></summary>
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⛓️ Active Vulkan swapchain resource currently managed by this instance.</summary>
        public VulkanSwapchain? Swapchain => swapchain;

        /// <summary>🚩 Indicates whether the target window is currently minimized with zero extent.</summary>
        public bool IsMinimized { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanSwapchainManager"/> class and constructs the initial swapchain.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Acquires required Vulkan extensions (<c>VK_KHR_swapchain</c> and <c>VK_KHR_surface</c>),
        ///         subscribes to window resize events on the engine event bus, and performs the first swapchain creation.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>Global Vulkan API entry point.</i></param>
        /// <param name="vkInstance">🪢 <i>Vulkan instance owning the presentation surface.</i></param>
        /// <param name="vkPhysicalDevice">📼 <i>Physical GPU selected by the engine.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical Vulkan device context.</i></param>
        /// <param name="vkSurface">🪞 <i>Vulkan window presentation surface.</i></param>
        /// <param name="graphicsFamily">🚦 <i>Queue family index supporting graphics operations.</i></param>
        /// <param name="presentFamily">🚦 <i>Queue family index supporting surface presentation.</i></param>
        /// <param name="eventBus">🎆 <i>Engine event bus for cross-module signaling.</i></param>
        /// <param name="logger">🖨️ <i>Engine logging system instance.</i></param>
        /// <param name="initialWidth">📋 <i>Initial target framebuffer width in pixels.</i></param>
        /// <param name="initialHeight">📋 <i>Initial target framebuffer height in pixels.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when required Vulkan extensions (<c>VK_KHR_swapchain</c> or <c>VK_KHR_surface</c>) are unavailable.
        /// </exception>
        public VulkanSwapchainManager(
            Vk             vkApi,
            Instance       vkInstance,
            PhysicalDevice vkPhysicalDevice,
            Device         vkDevice,
            SurfaceKHR     vkSurface,
            uint           graphicsFamily,
            uint           presentFamily,
            IEventBus      eventBus,
            ILogger        logger,
            uint           initialWidth,
            uint           initialHeight
            )
        {
            this.vkApi            = vkApi;
            this.vkInstance       = vkInstance;
            this.vkPhysicalDevice = vkPhysicalDevice;
            this.vkDevice         = vkDevice;
            this.vkSurface        = vkSurface;
            this.graphicsFamily   = graphicsFamily;
            this.presentFamily    = presentFamily;
            this.eventBus         = eventBus;
            this.logger           = logger;

            pendingWidth  = initialWidth;
            pendingHeight = initialHeight;

            // ═══ Acquire VK_KHR_swapchain device extension
            if (!vkApi.TryGetDeviceExtension(
                vkInstance,
                vkDevice,
                out khrSwapchain!
                ))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_swapchain extension not available."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_swapchain extension not available."
                );
            }

            // ═══ Acquire VK_KHR_surface instance extension
            if (!vkApi.TryGetInstanceExtension(vkInstance, out KhrSurface khrSurfaceExt))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_surface extension not available."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_surface extension not available."
                );
            }

            khrSurface = khrSurfaceExt;

            // ═══ Subscribe to resize events — no Vulkan code in the publisher
            eventBus.Subscribe<WindowResizedEvent>(OnWindowResized);

            // ═══ Create initial swapchain
            BuildInitialSwapchain();

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan Swapchain created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME-START
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Ensures that a valid swapchain exists before rendering the next frame.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         MUST be invoked on the main render thread prior to recording or submitting rendering commands.
        ///         If the swapchain was invalidated by a resize event, this method triggers <see cref="RecreateSwapchain"/> safely.
        ///     </para>
        /// </remarks>
        /// <returns>
        ///     <b>true</b> if rendering can proceed; otherwise <b>false</b> if rendering must be skipped (e.g., when minimized).
        /// </returns>
        public bool EnsureSwapchain()
        {
            if (IsMinimized)
                return false;

            if (Interlocked.Exchange(ref swapchainDirty, 0) == 1)
            {
                RecreateSwapchain();
            }

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Builds the initial swapchain instance without referencing a previous handle.
        /// </summary>
        private void BuildInitialSwapchain()
        {
            SwapchainBuildInfo buildInfo = QueryBuildInfo(previousSwapchain: default);
            swapchain                    = CreateSwapchain(buildInfo);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SWAPCHAIN LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Rebuilds the Vulkan swapchain while preserving the previous handle until all dependent resources have been recreated.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Flushes all pending GPU execution queues via <c>DeviceWaitIdle</c>, preserves the old swapchain handle
        ///         for driver memory optimization, recreates dependent framebuffers and image views, and frees obsolete resources.
        ///     </para>
        /// </remarks>
        private void RecreateSwapchain()
        {
            // ═══ TODO:
            // ═══ Recreate Depth Resources

            // ═══ TODO:
            // ═══ Recreate Graphics Pipeline Viewport/Scissor

            // ═══ TODO:
            // ═══ Re-record Command Buffers

            // ═══ TODO:
            // ═══ Frames In Flight synchronization

            // ═══ TODO:
            // ═══ Handle VK_ERROR_OUT_OF_DATE_KHR

            // ═══ TODO:
            // ═══ Handle VK_SUBOPTIMAL_KHR

            // ════════════════════════════════════════════════════════════════════════════════
            // RECREATE SWAPCHAIN
            // ════════════════════════════════════════════════════════════════════════════════
            logger.Trace(
                LogCategory,
                LogContext,
                $"Recreating swapchain: {pendingWidth}×{pendingHeight}"
            );

            // ═══ Wait until all GPU operations are finished
            vkApi.DeviceWaitIdle(vkDevice);

            VulkanSwapchain? oldSwapchain = swapchain;
            // ═══ Keep old handle alive for Vulkan driver optimization
            SwapchainKHR oldHandle        = oldSwapchain?.Handle ?? default;

            // ═══ Destroy dependent first
            oldSwapchain?.DestroyFrameBuffer();
            oldSwapchain?.DestroyRenderPass();
            oldSwapchain?.DestroyImageViews();

            // ═══ Recreate swapchain
            SwapchainBuildInfo buildInfo = QueryBuildInfo(oldHandle);
            swapchain                    = CreateSwapchain(buildInfo);

            // ═══ Destroy old swapchain handle last
            if (oldHandle.Handle != 0)
            {
                khrSwapchain.DestroySwapchain(
                    vkDevice,
                    oldHandle,
                    null
                    );

                logger.Trace(
                    LogCategory,
                    LogContext,
                    "Destroyed old swapchain handle."
                );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Instantiates and initializes a new <see cref="VulkanSwapchain"/> instance from build parameters.
        /// </summary>
        /// <param name="buildInfo">📋 <i>Immutable snapshot of query parameters and surface properties.</i></param>
        /// <returns>🚀 <i>Fully constructed Vulkan swapchain resource wrapper.</i></returns>
        private VulkanSwapchain CreateSwapchain(in SwapchainBuildInfo buildInfo)
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Creating swapchain resource."
            );

            VulkanSwapchain swapchain = new(
                vkApi,
                vkDevice,
                khrSwapchain,
                logger
            );

            swapchain.Build(buildInfo);

            logger.Debug(
                LogCategory,
                LogContext,
                "Swapchain resource created."
            );

            return swapchain;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENT BUS BRIDGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎆 Event handler bridging window resize event payloads to the swapchain invalidation interface.
        /// </summary>
        /// <param name="e">📋 <i>Window resized event payload containing updated dimensions.</i></param>
        private void OnWindowResized(WindowResizedEvent e)
            => OnSwapchainInvalidated(e.Width, e.Height);

        // ════════════════════════════════════════════════════════════════════════════════
        // SWAPCHAIN INVALIDATION HANDLER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         Updates pending swapchain dimensions and atomically sets the dirty flag.
        ///         If dimensions are zero (e.g., window minimization), setting <see cref="IsMinimized"/> disables rendering.
        ///     </para>
        /// </remarks>
        public void OnSwapchainInvalidated(uint width, uint height)
        {
            // ═══ Vulkan cannot create a valid swapchain for a minimized window
            if (width == 0 || height == 0)
            {
                IsMinimized = true;

                logger.Trace(
                    LogCategory,
                    LogContext,
                    "Minimized — swapchain rebuild deferred."
                );

                return;
            }

            IsMinimized = false;

            pendingWidth  = width;
            pendingHeight = height;

            Interlocked.Exchange(ref swapchainDirty, 1);

            logger.Trace(
                LogCategory,
                LogContext,
                $"Swapchain invalidated: {width}×{height}"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // QUERY BUILD INFO
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Queries physical GPU surface capabilities, formats, and present modes to form a build parameter snapshot.
        /// </summary>
        /// <param name="previousSwapchain">⛓️ <i>Previous swapchain handle used for driver allocation optimizations.</i></param>
        /// <returns>📦 <i>Immutable snapshot of all swapchain construction parameters.</i></returns>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when physical surface capabilities, formats, or present modes fail to query or return empty.
        /// </exception>
        private SwapchainBuildInfo QueryBuildInfo(
            SwapchainKHR previousSwapchain
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Querying swapchain surface capabilities."
            );

            Result capResult = khrSurface.GetPhysicalDeviceSurfaceCapabilities(
                vkPhysicalDevice,
                vkSurface,
                out SurfaceCapabilitiesKHR caps
            );

            if (capResult != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Surface capability query failed: {capResult}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to query surface capabilities: {capResult}"
                );
            }

            // ═══ Query surface formats
            uint formatCount = 0;

            khrSurface.GetPhysicalDeviceSurfaceFormats(
                vkPhysicalDevice,
                vkSurface,
                ref formatCount,
                null
                );

            if (formatCount == 0)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "Surface returned zero formats."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} No Vulkan surface formats available."
                );
            }

            SurfaceFormatKHR[] formats = new SurfaceFormatKHR[formatCount];

            fixed (SurfaceFormatKHR* pFormats = formats)
                khrSurface.GetPhysicalDeviceSurfaceFormats(
                    vkPhysicalDevice,
                    vkSurface,
                    ref formatCount,
                    pFormats
                    );

            // ═══ Query present modes
            uint modeCount = 0;
            khrSurface.GetPhysicalDeviceSurfacePresentModes(vkPhysicalDevice,
                vkSurface,
                ref modeCount,
                null
                );

            if (modeCount == 0)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "Surface returned zero present modes."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} No Vulkan present modes available."
                );
            }

            PresentModeKHR[] presentModes = new PresentModeKHR[modeCount];

            fixed (PresentModeKHR* pModes = presentModes)
                khrSurface.GetPhysicalDeviceSurfacePresentModes(
                    vkPhysicalDevice,
                    vkSurface,
                    ref modeCount,
                    pModes
                    );

            logger.Debug(
                LogCategory,
                LogContext,
                $"Queried {formatCount} formats and {modeCount} present modes."
            );

            return new SwapchainBuildInfo
            {
                Capabilities   = caps,
                Formats        = formats,
                PresentModes   = presentModes,

                Surface        = vkSurface,

                OldSwapchain   = previousSwapchain,

                FallbackWidth  = pendingWidth,
                FallbackHeight = pendingHeight,

                GraphicsFamily = graphicsFamily,
                PresentFamily  = presentFamily
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Unsubscribes from engine events, waits for GPU completion, and releases all managed swapchain resources.
        /// </summary>
        public void Dispose()
        {
            if (isDisposed)
                return;

            vkApi.DeviceWaitIdle(vkDevice);

            eventBus.Unsubscribe<WindowResizedEvent>(OnWindowResized);

            swapchain?.Destroy();

            swapchain = null;

            isDisposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "Vulkan Swapchain destroyed."
            );
        }
    }
}
