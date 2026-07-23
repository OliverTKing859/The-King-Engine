using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;

using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPasses.VkRenderPass;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VKSwapchain.VkFrameBuffer;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VKSwapchain.VkSwapchainManager;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VKSwapchain.VkSwapchain
{
    /// <summary>
    /// Represents a Vulkan swapchain and its associated image resources.
    /// Owns the native VkSwapchainKHR handle, swapchain images, and image views.
    /// 
    /// This class does NOT manage swapchain lifecycle timing or recreation.
    /// Those responsibilities are handled by VulkanSwapchainManager.
    /// </summary>
    /// <remarks>
    /// This class owns only native Vulkan swapchain-related resources such as:
    /// <list type="bullet">
    /// <item><description><c>VkSwapchainKHR</c></description></item>
    /// <item><description><c>VkImage</c> handles</description></item>
    /// <item><description><c>VkImageView</c> handles</description></item>
    /// </list>
    /// <para>
    /// Swapchain orchestration, synchronization, recreation timing,
    /// and lifecycle management are handled externally by
    /// <see cref="VulkanSwapchainManager"/>.
    /// </para>
    ///     <para>
    ///         🧱 Related components:
    ///         <see cref="VulkanBackend"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanSwapchain
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext = "Swapchain";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk     vkApi;
        // ═══ Logical device for swapchain creation/destruction
        private readonly Device vkDevice;

        // ═══ VK_KHR_swapchain extension wrapper
        private readonly KhrSwapchain khrSwapchain;
        // ═══ Native Vulkan swapchain handle (VkSwapchainKHR)
        private          SwapchainKHR handle;

        // ═══ Current swapchain creation snapshot
        private SwapchainBuildInfo buildInfo;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native Vulkan swapchain handle (VkSwapchainKHR).
        /// This handle is owned by the VulkanSwapchain instance and is recreated
        /// whenever the swapchain is rebuilt due to resize or surface changes.
        /// </summary>
        public SwapchainKHR Handle => handle;

        /// <summary>
        /// Gets the Vulkan swapchain images retrieved from the driver.
        /// </summary>
        /// <remarks>
        /// These image handles are owned by the Vulkan driver and must not
        /// be destroyed manually.
        /// </remarks>
        public Image[]     Images      { get; private set; } = [];
        /// <summary>
        /// Gets the image views created for each swapchain image.
        /// </summary>
        public ImageView[] ImageViews  { get; private set; } = [];
        /// <summary>
        /// Gets the pixel format selected for the swapchain images.
        /// </summary>
        public Format      ImageFormat { get; private set; }

        /// <summary>
        /// Gets the resolved render extent of the swapchain.
        /// </summary>
        public Extent2D Extent { get; private set; }

        /// <summary>
        /// Gets the render pass derived from the current swapchain format.
        /// </summary>
        public VulkanRenderPass?  RenderPass { get; private set; }

        /// <summary>
        /// Gets the framebuffers created for the current swapchain images.
        /// </summary>
        public VulkanFrameBuffer? FrameBuffer { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="VulkanSwapchain"/> class.
        /// </summary>
        /// <param name="vkApi">
        /// Global Vulkan API entry point.
        /// </param>
        /// <param name="vkDevice">
        /// Logical Vulkan device.
        /// </param>
        /// <param name="khrSwapchain">
        /// VK_KHR_swapchain extension wrapper.
        /// </param>
        /// <param name="logger">
        /// Engine logger implementation.
        /// </param>
        public VulkanSwapchain(
            Vk           vkApi,
            Device       vkDevice,
            KhrSwapchain khrSwapchain,
            ILogger      logger
            )
        {
            this.vkApi        = vkApi;
            this.vkDevice     = vkDevice;
            this.khrSwapchain = khrSwapchain;
            this.logger       = logger;
        }

        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Builds the Vulkan swapchain and all dependent image views.
        /// </summary>
        /// <param name="buildInfo">
        /// Immutable swapchain creation snapshot.
        /// </param>
        /// <remarks>
        /// This method must only be called by
        /// <see cref="VulkanSwapchainManager"/>.
        /// </remarks>
        internal void Build(in SwapchainBuildInfo buildInfo)
        {
            this.buildInfo = buildInfo;

            logger.Debug(
                LogCategory,
                LogContext,
                "Building Vulkan swapchain."
            );

            CreateSwapchain(buildInfo);
            RetrieveSwapchainImages();
            CreateImageViews();
            CreateRenderPass();
            CreateFrameBuffer();

            logger.Debug(
                LogCategory,
                LogContext,
                $"Built | Extent: {Extent.Width}x{Extent.Height} | Format: {ImageFormat}"
            );
        }

        // ════════════════════════════════════════════════════════════
        // DESTROY PARTIAL
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Destroys all Vulkan resources owned by this swapchain.
        /// </summary>
        /// <remarks>
        /// This method must only be called by
        /// <see cref="VulkanSwapchainManager"/>.
        /// </remarks>
        internal void Destroy()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Destroying Vulkan swapchain resources."
            );

            DestroyFrameBuffer();
            DestroyRenderPass();
            DestroyImageViews();
            DestroyHandle();
            ResetState();

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan swapchain destroyed."
            );
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE — SWAPCHAIN CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates the native Vulkan swapchain handle.
        /// </summary>
        /// <param name="info">
        /// Immutable swapchain creation snapshot.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when Vulkan swapchain creation fails.
        /// </exception>
        private void CreateSwapchain(in SwapchainBuildInfo info)
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Creating native Vulkan swapchain."
            );

            // ═══ Select preferred surface format
            SurfaceFormatKHR selectedFormat = ChooseSurfaceFormat(info.Formats);
            ImageFormat = selectedFormat.Format;

            // ═══ Prefer MAILBOX presentation mode when available
            PresentModeKHR selectedPresentMode = ChoosePresentMode(info.PresentModes);

            logger.Debug(
                LogCategory,
                LogContext,
                $"Selected present mode: {selectedPresentMode}"
            );

            // ═══ Resolve swapchain extent
            SurfaceCapabilitiesKHR caps = info.Capabilities;

            Extent2D extent;

            if (caps.CurrentExtent.Width != uint.MaxValue)
            {
                extent = caps.CurrentExtent;
            }
            else
            {
                extent = new Extent2D(
                    Math.Clamp(
                        info.FallbackWidth,
                        caps.MinImageExtent.Width,
                        caps.MaxImageExtent.Width
                    ),

                    Math.Clamp(
                        info.FallbackHeight,
                        caps.MinImageExtent.Height,
                        caps.MaxImageExtent.Height
                    )
                );
            }

            Extent = extent;

            logger.Debug(
                LogCategory,
                LogContext,
                $"Resolved extent: {extent.Width}x{extent.Height}"
            );

            // ═══ Prefer one additional image beyond minimum
            uint imageCount = caps.MinImageCount + 1;

            if (caps.MaxImageCount > 0 &&
                imageCount > caps.MaxImageCount)
            {
                imageCount = caps.MaxImageCount;
            }

            bool singleFamily = info.GraphicsFamily == info.PresentFamily;

            uint[] queueFamilyIndices =
            [
                info.GraphicsFamily,
                info.PresentFamily
            ];

            fixed (uint* pQueueFamilies = queueFamilyIndices)
            {
                SwapchainCreateInfoKHR createInfoKHR = new()
                {
                    SType                 = StructureType.SwapchainCreateInfoKhr,
                    Surface               = info.Surface,

                    MinImageCount         = imageCount,

                    ImageFormat           = selectedFormat.Format,
                    ImageColorSpace       = selectedFormat.ColorSpace,
                    ImageExtent           = extent,
                    ImageArrayLayers      = 1,
                    ImageUsage            = ImageUsageFlags.ColorAttachmentBit |
                                            ImageUsageFlags.TransferDstBit,

                    // ═══ Use EXCLUSIVE when queues are identical
                    ImageSharingMode      = singleFamily
                        ? SharingMode.Exclusive
                        : SharingMode.Concurrent,

                    QueueFamilyIndexCount =
                    singleFamily
                        ? 0u
                        : 2u,
                    PQueueFamilyIndices   = singleFamily
                        ? null
                        : pQueueFamilies,

                    PreTransform          = caps.CurrentTransform,

                    CompositeAlpha        = CompositeAlphaFlagsKHR.OpaqueBitKhr,

                    PresentMode           = selectedPresentMode,

                    Clipped               = Vk.True,

                    // ═══ Allow driver-side swapchain recycling
                    OldSwapchain          = info.OldSwapchain
                };

                Result result = khrSwapchain.CreateSwapchain(
                    vkDevice,
                    &createInfoKHR,
                    null,
                    out handle
                );

                if (result != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"Swapchain creation failed: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Swapchain creation failed: {result}"
                    );
                }
            }

            logger.Debug(LogCategory, LogContext,
                $"Swapchain created successfully. Extent: {extent.Width}×{extent.Height} | " +
                $"Format: {selectedFormat.Format} | " +
                $"PresentMode: {selectedPresentMode} | " +
                $"Images: {imageCount}"
            );
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE — CHOOSE SURFACE FORMAT
        // ════════════════════════════════════════════════════════════
        private static SurfaceFormatKHR ChooseSurfaceFormat(SurfaceFormatKHR[] formats)
        {
            // ════════════════════════════════════════════════════════════
            // PRIORITY 1 — Ideal format (standard modern swapchain)
            // ════════════════════════════════════════════════════════════
            for (int i = 0; i < formats.Length; i++)
            {
                var f = formats[i];
                if (f.Format == Format.B8G8R8A8Unorm &&
                    f.ColorSpace == ColorSpaceKHR.SpaceSrgbNonlinearKhr)
                {
                    return f;
                }
            }

            // ════════════════════════════════════════════════════════════
            // PRIORITY 2 — Alternative SRGB formats
            // ════════════════════════════════════════════════════════════
            for (int i = 0; i < formats.Length; i++)
            {
                var f = formats[i];
                if (f.ColorSpace == ColorSpaceKHR.SpaceSrgbNonlinearKhr)
                {
                    return f;
                }
            }

            // ════════════════════════════════════════════════════════════
            // PRIORITY 3 — Fallback: just pick first available format
            // ════════════════════════════════════════════════════════════
            return formats[0];
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE — CHOOSE SURFACE FORMAT WITH HDR 🌞
        // ════════════════════════════════════════════════════════════
        private static SurfaceFormatKHR ChooseSurfaceFormatWithHDR(SurfaceFormatKHR[] formats)
        {
            // HDR candidate (future-proof)
            for (int i = 0; i < formats.Length; i++)
            {
                var f = formats[i];
                if (f.Format == Format.R16G16B16A16Sfloat &&
                    f.ColorSpace == ColorSpaceKHR.SpaceHdr10ST2084Ext)
                {
                    return f;
                }
            }

            // fallback to SDR pipeline
            return ChooseSurfaceFormat(formats);
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE — CHOOSE PRESENT MODES
        // ════════════════════════════════════════════════════════════
        private static PresentModeKHR ChoosePresentMode(PresentModeKHR[] modes)
        {
            // ════════════════════════════════════════════════════════════
            // PRIORITY 1 — Low latency, best modern option
            // ════════════════════════════════════════════════════════════
            for (int i = 0; i < modes.Length; i++)
            {
                if (modes[i] == PresentModeKHR.MailboxKhr)
                    return modes[i];
            }

            // ════════════════════════════════════════════════════════════
            // PRIORITY 2 — Reduced latency fallback
            // ════════════════════════════════════════════════════════════
            for (int i = 0; i < modes.Length; i++)
            {
                if (modes[i] == PresentModeKHR.ImmediateKhr)
                    return modes[i];
            }

            // ════════════════════════════════════════════════════════════
            // PRIORITY 3 — Guaranteed Vulkan baseline
            // ════════════════════════════════════════════════════════════
            return PresentModeKHR.FifoKhr;
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE — IMAGE RETRIEVAL
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Retrieves all swapchain image handles from the Vulkan driver.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when image retrieval fails or no images are returned.
        /// </exception>
        private void RetrieveSwapchainImages()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Retrieving swapchain images."
            );

            // ═══ First query retrieves image count
            uint imageCount = 0;

            Result countResult = khrSwapchain.GetSwapchainImages(
                vkDevice,
                Handle,
                ref imageCount,
                null
                );

            if (countResult != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to query swapchain image count: {countResult}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to query swapchain image count: {countResult}"
                );
            }

            if (imageCount == 0)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "Swapchain returned zero images."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Swapchain returned zero images."
                );
            }

            // ═══ Allocate managed image array
            Images = new Image[imageCount];

            fixed (Image* pImages = Images)
            {
                // ═══ Second query retrieves image handles
                Result retrieveResult = khrSwapchain.GetSwapchainImages(
                    vkDevice,
                    Handle,
                    ref imageCount,
                    pImages
                    );

                if (retrieveResult != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"Failed to retrieve swapchain images: {retrieveResult}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Failed to retrieve swapchain images: {retrieveResult}"
                    );
                }
            }

            logger.Debug(
                LogCategory,
                LogContext,
                $"Retrieved {Images.Length} swapchain images."
            );
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE — IMAGE VIEW CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates one image view for every swapchain image.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when Vulkan image view creation fails.
        /// </exception>
        private void CreateImageViews()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Creating swapchain image views."
            );

            ImageViews = new ImageView[Images.Length];

            for (int i = 0; i < Images.Length; i++)
            {
                ImageViewCreateInfo createInfo = new()
                {
                    SType    = StructureType.ImageViewCreateInfo,

                    Image    = Images[i],

                    ViewType = ImageViewType.Type2D,

                    Format   = ImageFormat,

                    // ═══ Identity channel mapping
                    Components = new ComponentMapping
                    {
                        R = ComponentSwizzle.Identity,
                        G = ComponentSwizzle.Identity,
                        B = ComponentSwizzle.Identity,
                        A = ComponentSwizzle.Identity
                    },

                    // ═══ Single mip level and single array layer
                    SubresourceRange = new ImageSubresourceRange
                    {
                        AspectMask     = ImageAspectFlags.ColorBit,

                        BaseMipLevel   = 0,
                        LevelCount     = 1,

                        BaseArrayLayer = 0,
                        LayerCount     = 1
                    }
                };

                ImageView imageView;

                Result result = vkApi.CreateImageView(
                    vkDevice,
                    &createInfo,
                    null,
                    &imageView
                    );

                if (result != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"Failed to create image view [{i}]: {result}"
                    );


                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Failed to create image view [{i}]: {result}"
                    );
                }

                ImageViews[i] = imageView;

                logger.Trace(
                    LogCategory,
                    LogContext,
                    $"Image view [{i}] created."
                );
            }

            logger.Debug(
                LogCategory,
                LogContext,
                $"Created {ImageViews.Length} image views."
            );
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE — RENDER PASS CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates the swapchain render pass from the current swapchain format.
        /// </summary>
        private void CreateRenderPass()
        {
            RenderPass = new VulkanRenderPass(
                vkApi,
                vkDevice,
                ImageFormat,
                logger
            );

            logger.Debug(
                LogCategory,
                LogContext,
                "Render pass create."
            );
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE — FRAME BUFFER CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates the framebuffers for all swapchain images.
        /// </summary>
        private void CreateFrameBuffer()
        {
            FrameBuffer = new VulkanFrameBuffer(
                vkApi,
                vkDevice,
                RenderPass!.Handle,
                ImageViews,
                Extent,
                logger
            );

            logger.Debug(
                LogCategory,
                LogContext,
                "Framebuffers created."
            );
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE — DESTROY HELPERS
        // ════════════════════════════════════════════════════════════
        /// </summary>
        /// Destroys the framebuffers owned by this swapchain node.
        /// </summary>
        internal void DestroyFrameBuffer()
        {
            FrameBuffer?.Dispose();
            FrameBuffer = null;
        }

        // ════════════════════════════════════════════════════════════
        /// </summary>
        /// Destroys the render pass owned by this swapchain node.
        /// </summary>
        internal void DestroyRenderPass()
        {
            RenderPass?.Dispose();
            RenderPass = null;
        }

        /// <summary>
        /// Destroys all image views created for the swapchain images.
        /// </summary>
        /// <remarks>
        /// The native swapchain handle itself remains alive so it may still be
        /// passed into <c>OldSwapchain</c> during recreation.
        /// This method must only be called by
        /// <see cref="VulkanSwapchainManager"/>.
        /// </remarks>
        internal void DestroyImageViews()
        {
            // ═══ Destroy all Vulkan image view handles
            for (int i = 0; i < ImageViews.Length; i++)
            {
                if (ImageViews[i].Handle != 0)
                {
                    vkApi.DestroyImageView(
                        vkDevice,
                        ImageViews[i],
                        null
                    );

                    logger.Trace(
                        LogCategory,
                        LogContext,
                        $"ImageView [{i}] destroyed."
                    );
                }
            }

            ImageViews = [];

            logger.Debug(
                LogCategory,
                LogContext,
                "All image views destroyed."
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Destroys the native <c>VkSwapchainKHR</c> handle.
        /// </summary>
        /// <remarks>
        /// This method must only be called by
        /// <see cref="VulkanSwapchainManager"/>.
        /// </remarks>
        internal void DestroyHandle()
        {
            // ═══ Prevent duplicate destruction
            if (Handle.Handle == 0)
                return;

            khrSwapchain.DestroySwapchain(
                vkDevice,
                Handle,
                null
                );

            handle = default;

            logger.Debug(
                LogCategory,
                LogContext,
                "Destroyed Swapchain Handle"
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Resets all resource state after destruction.
        /// </summary>
        private void ResetState()
        {
            Images      = [];
            ImageViews  = [];
            ImageFormat = default;
            Extent      = default;
        }

        // ════════════════════════════════════════════════════════════
        // 🧠 ARCHITECTURE — GPU RESOURCE NODE SYSTEM (TODO)
        // ════════════════════════════════════════════════════════════
        //
        // CURRENT STATE:
        // - Swapchain acts as a combined resource container
        // - RenderPass + Framebuffer are tightly coupled to swapchain
        // - Manager orchestrates lifecycle externally
        //
        // TARGET STATE (FUTURE REFACTOR):
        //
        // 👉 Swapchain becomes a full GPU Resource Node
        //    - Owns VkSwapchainKHR
        //    - Owns ImageViews
        //    - Owns RenderPass (format-driven)
        //    - Owns Framebuffers (image-driven)
        //
        // 👉 RenderPass becomes format-driven immutable node
        //    - Created from SwapchainFormat
        //    - No external lifecycle control
        //
        // 👉 Framebuffer becomes image-bound node
        //    - Recreated only when image set changes
        //
        // 👉 Manager becomes pure orchestration layer
        //    - Only triggers Rebuild() / Destroy()
        //    - No direct GPU resource construction
        //
        // 👉 Future extensions:
        //    - DepthBufferNode (per swapchain extent)
        //    - MSAAResolveNode
        //    - RenderGraph integration
        //    - Multi-swapchain support (multi-window)
        //    - Frame-in-flight dependency graph
        //
        // ════════════════════════════════════════════════════════════
    }
}
