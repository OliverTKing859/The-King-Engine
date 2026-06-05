using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;

using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.API.Vulkan.Swapchain;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Event;

using TKingEngine.Infrastructure.Graphics.Vulkan.Rendering.RenderPass;
using TKingEngine.Infrastructure.Graphics.Vulkan.Swapchain.FrameBuffer;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Swapchain
{
    /// <summary>
    /// Central orchestrator responsible for the complete Vulkan swapchain lifecycle.
    /// </summary>
    /// <remarks>
    /// This manager owns swapchain creation, recreation, synchronization boundaries,
    /// resize handling, and destruction.
    /// <para>
    /// Resize events are received through the engine event bus and converted into
    /// deferred swapchain invalidation requests using a dirty-flag system.
    /// </para>
    /// <para>
    /// Actual GPU resource recreation is executed safely at the beginning of the
    /// next render frame via <see cref="EnsureSwapchain"/>.
    /// </para>
    /// 
    /// Future extensions:
    /// - Frames in Flight synchronization
    /// - VK_ERROR_OUT_OF_DATE_KHR handling
    /// - VK_SUBOPTIMAL_KHR handling
    /// - Dynamic rendering support
    /// - RenderGraph integration
    /// - Multi-window rendering
    /// </remarks>
    public sealed unsafe class VulkanSwapchainManager : ISwapchainInvalidationHandler, IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;
        // ═══ Vulkan instance owning this surface
        private readonly Instance vkInstance;

        // ═══ Physical device used for capability queries
        private readonly PhysicalDevice vkPhysicalDevice;
        // ═══ Logical device for swapchain creation
        private readonly Device vkDevice;

        // ═══ KHR swapchain extension
        private readonly KhrSwapchain khrSwapchain;
        // ═══ KHR surface extension for capability queries
        private readonly KhrSurface khrSurface;
        // ═══ Target presentation surface
        private readonly SurfaceKHR vkSurface;

        // ═══ Queue family index used for graphics commands
        private readonly uint graphicsFamily;
        // ═══ Queue family index used for presentation
        private readonly uint presentFamily;

        // ═══ Engine Event
        private readonly IEventBus eventBus;
        // ═══ Engine logger
        private readonly ILogger logger;

        // ═══ Current swapchain resource
        private VulkanSwapchain? swapchain;

        // ═══ Vulkan Render Pass
        private VulkanRenderPass? renderPass;

        // ═══ Vulkan Frame Buffer
        private VulkanFrameBuffer? frameBuffer;

        // ═══ Dirty-flag state: set by OnSwapchainInvalidated, consumed by EnsureSwapchain
        private bool swapchainDirty;
        private uint pendingWidth;
        private uint pendingHeight;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the currently active Vulkan swapchain resource.
        /// </summary>
        /// <remarks>
        /// Returns <see langword="null"/> before the initial swapchain build.
        /// </remarks>
        public VulkanSwapchain? Swapchain => swapchain;

        /// <summary>
        /// Gets the currently active Vulkan render pass, or <see langword="null"/>
        /// before the first swapchain build.
        /// </summary>
        /// <remarks>
        /// The render pass is owned and managed exclusively by this manager.
        /// Callers must treat the returned reference as read-only and must not
        /// dispose it manually.
        /// </remarks>
        public VulkanRenderPass? RenderPass => renderPass;

        /// <summary>
        /// Gets the currently active Vulkan framebuffer collection, or <see langword="null"/>
        /// before the first swapchain build.
        /// </summary>
        /// <remarks>
        /// One framebuffer per swapchain image. The collection is owned and managed
        /// exclusively by this manager and is replaced on every swapchain recreation.
        /// Callers must not dispose it manually.
        /// </remarks>
        public VulkanFrameBuffer? FrameBuffer => frameBuffer;

        /// <summary>
        /// Gets whether the window is currently minimized.
        /// </summary>
        /// <remarks>
        /// Rendering and presentation must be skipped while minimized because
        /// Vulkan surfaces cannot create valid swapchains with a zero extent.
        /// </remarks>
        public bool IsMinimized { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="VulkanSwapchainManager"/> class.
        /// </summary>
        /// <param name="vkApi">
        /// Global Vulkan API entry point.
        /// </param>
        /// <param name="vkInstance">
        /// Vulkan instance owning the presentation surface.
        /// </param>
        /// <param name="vkPhysicalDevice">
        /// Physical GPU selected by the engine.
        /// </param>
        /// <param name="vkDevice">
        /// Logical Vulkan device.
        /// </param>
        /// <param name="vkSurface">
        /// Vulkan presentation surface.
        /// </param>
        /// <param name="graphicsFamily">
        /// Queue family index used for graphics commands.
        /// </param>
        /// <param name="presentFamily">
        /// Queue family index used for presentation.
        /// </param>
        /// <param name="eventBus">
        /// Engine-wide event bus.
        /// </param>
        /// <param name="logger">
        /// Engine logger implementation.
        /// </param>
        /// <param name="initialWidth">
        /// Initial framebuffer width in pixels.
        /// </param>
        /// <param name="initialHeight">
        /// Initial framebuffer height in pixels.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when required Vulkan extensions are unavailable.
        /// </exception>
        public VulkanSwapchainManager(
            Vk vkApi,
            Instance vkInstance,
            PhysicalDevice vkPhysicalDevice,
            Device vkDevice,
            SurfaceKHR vkSurface,
            uint graphicsFamily,
            uint presentFamily,
            IEventBus eventBus,
            ILogger logger,
            uint initialWidth,
            uint initialHeight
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
            if (!vkApi.TryGetDeviceExtension(vkInstance, vkDevice, out khrSwapchain!))
            {
                throw new InvalidOperationException(
                    "VK_KHR_swapchain extension not available."
                );
            }

            // ═══ Acquire VK_KHR_surface instance extension
            if (!vkApi.TryGetInstanceExtension(vkInstance, out KhrSurface khrSurfaceExt))
            {
                throw new InvalidOperationException(
                    "VK_KHR_surface extension not available."
                );
            }

            khrSurface = khrSurfaceExt;

            // ═══ Subscribe to resize events — no Vulkan code in the publisher
            eventBus.Subscribe<WindowResizedEvent>(OnWindowResized);

            // ═══ Create initial swapchain
            BuildInitialSwapchain();

            logger.Info("VULKAN:Swapchain",
                "Vulkan Swapchain created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // FRAME-START
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Ensures that the swapchain is valid before rendering begins.
        /// </summary>
        /// <remarks>
        /// This method must be called at the beginning of every render frame,
        /// before any rendering or presentation commands are submitted.
        /// <para>
        /// Deferred swapchain recreation requests are processed here safely.
        /// </para>
        /// </remarks>
        /// <returns>
        /// <see langword="true"/> when rendering may continue;
        /// otherwise <see langword="false"/> when rendering must be skipped.
        /// </returns>
        public bool EnsureSwapchain()
        {
            if (IsMinimized)
                return false;

            if (swapchainDirty)
            {
                swapchainDirty = false;
                RecreateSwapchain();
            }

            return true;
        }

        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Builds the swapchain for the first time (no previous handle).
        /// </summary>
        private void BuildInitialSwapchain()
        {
            SwapchainBuildInfo buildInfo = QueryBuildInfo(previousSwapchain: default);
            swapchain = CreateSwapchain(buildInfo);

            CreateDependentResource();
        }

        // ════════════════════════════════════════════════════════════
        // INTERNAL LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Recreates the Vulkan swapchain and all dependent resources.
        /// </summary>
        /// <remarks>
        /// The recreation process keeps the old native swapchain alive temporarily
        /// so the Vulkan driver may recycle internal memory using
        /// <c>OldSwapchain</c>.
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

            // ════════════════════════════════════════════════════════════
            // RECREATE SWAPCHAIN
            // ════════════════════════════════════════════════════════════
            logger.Info("VULKAN:Swapchain",
                $"Recreating swapchain: {pendingWidth}×{pendingHeight}"
            );

            // ═══ Wait until all GPU operations are finished
            vkApi.DeviceWaitIdle(vkDevice);

            // ═══ Backup old resources
            var oldSwapchain = swapchain;
            var oldRenderpass = renderPass;
            var oldFrameBuffer = frameBuffer;

            // ═══ Keep old handle alive for Vulkan driver optimization
            SwapchainKHR oldHandle = oldSwapchain?.Handle ?? default;

            // ═══ Destroy dependent first
            frameBuffer?.Dispose();
            renderPass?.Dispose();
            oldSwapchain?.DestroyImageViews();

            // ═══ Recreate swapchain
            SwapchainBuildInfo buildInfo = QueryBuildInfo(oldHandle);
            swapchain = CreateSwapchain(buildInfo);

            CreateDependentResource();

            // ═══ Destroy old swapchain handle last
            if (oldHandle.Handle != 0)
            {
                khrSwapchain.DestroySwapchain(
                    vkDevice,
                    oldHandle,
                    null
                    );

                logger.Debug("VULKAN:Swapchain",
                    "Destroyed old swapchain handle."
                );
            }

            logger.Info("VULKAN:Swapchain",
                "Swapchain recreation completed successfully."
            );
        }

        private void CreateDependentResource()
        {
            renderPass = new VulkanRenderPass(
                vkApi,
                vkDevice,
                swapchain!.ImageFormat,
                logger
            );

            frameBuffer = new VulkanFrameBuffer(
                vkApi,
                vkDevice,
                renderPass.Handle,
                swapchain.ImageViews,
                swapchain.Extent,
                logger
            );
        }

        /// <summary>
        /// Creates and builds a new swapchain resource.
        /// </summary>
        /// <param name="buildInfo">
        /// Immutable swapchain creation data snapshot.
        /// </param>
        /// <returns>
        /// Fully initialized Vulkan swapchain resource.
        /// </returns>
        private VulkanSwapchain CreateSwapchain(in SwapchainBuildInfo buildInfo)
        {
            logger.Debug("VULKAN:Swapchain",
                "Creating swapchain resource."
            );

            VulkanSwapchain swapchain = new(
                vkApi,
                vkDevice,
                khrSwapchain,
                logger
            );

            swapchain.Build(buildInfo);

            logger.Debug("VULKAN:Swapchain",
                "Swapchain resource created."
            );

            return swapchain;
        }

        // ════════════════════════════════════════════════════════════
        // EVENT BUS BRIDGE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Receives resize events from the engine event bus.
        /// </summary>
        /// <param name="e">
        /// Resize event payload.
        /// </param>
        private void OnWindowResized(WindowResizedEvent e)
            => OnSwapchainInvalidated(e.Width, e.Height);

        // ════════════════════════════════════════════════════════════
        // ISwapchainInvalidationHandler
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// This method never performs immediate GPU operations.
        /// <para>
        /// Instead, it stores the new framebuffer size and marks the
        /// swapchain for deferred recreation at the next safe frame boundary.
        /// </para>
        /// </remarks>
        public void OnSwapchainInvalidated(uint width, uint height)
        {
            // ═══ Vulkan cannot create a valid swapchain for a minimized window
            if (width == 0 || height == 0)
            {
                IsMinimized = true;
                logger.Debug("VULKAN:Swapchain",
                    "Minimized — swapchain rebuild deferred."
                );

                return;
            }

            IsMinimized = false;

            pendingWidth = width;
            pendingHeight = height;

            swapchainDirty = true;

            logger.Debug("VULKAN:Swapchain",
                $"Swapchain invalidated: {width}×{height}"
            );
        }

        // ════════════════════════════════════════════════════════════
        // QUERY BUILD INFO
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Queries all Vulkan surface capabilities required for swapchain creation.
        /// </summary>
        /// <param name="previousSwapchain">
        /// Previous swapchain handle used for Vulkan driver optimization.
        /// </param>
        /// <returns>
        /// Immutable snapshot containing all swapchain creation data.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when required surface information cannot be queried.
        /// </exception>
        private SwapchainBuildInfo QueryBuildInfo(SwapchainKHR previousSwapchain)
        {
            logger.Debug("VULKAN:Swapchain",
                "Querying swapchain surface capabilities."
            );

            Result capResult = khrSurface.GetPhysicalDeviceSurfaceCapabilities(
                vkPhysicalDevice, vkSurface, out SurfaceCapabilitiesKHR caps);

            if (capResult != Result.Success)
            {
                logger.Error("VULKAN:Swapchain",
                    $"Surface capability query failed: {capResult}"
                );

                throw new InvalidOperationException(
                    $"Failed to query surface capabilities: {capResult}"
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
                logger.Error("VULKAN:Swapchain",
                    "Surface returned zero formats."
                );

                throw new InvalidOperationException(
                    "No Vulkan surface formats available."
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
                logger.Error("VULKAN:Swapchain",
                    "Surface returned zero present modes."
                );

                throw new InvalidOperationException(
                    "No Vulkan present modes available."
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

            logger.Debug("VULKAN:Swapchain",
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

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Releases all swapchain-related resources owned by this manager.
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
            logger.Debug("VULKAN:Swapchain",
                "Vulkan Swapchain destroyed."
            );
        }
    }
}
