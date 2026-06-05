using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Swapchain
{
    /// <summary>
    /// Pure Vulkan GPU resource.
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
    /// </remarks>
    public sealed unsafe class VulkanSwapchain
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;
        // ═══ Logical device for swapchain creation/destruction
        private readonly Device vkDevice;

        // ═══ VK_KHR_swapchain extension wrapper
        private readonly KhrSwapchain khrSwapchain;

        // ═══ Engine logger
        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native <c>VkSwapchainKHR</c> handle.
        /// </summary>
        public SwapchainKHR Handle { get; private set; }

        /// <summary>
        /// Gets the Vulkan swapchain images retrieved from the driver.
        /// </summary>
        /// <remarks>
        /// These image handles are owned by the Vulkan driver and must not
        /// be destroyed manually.
        /// </remarks>
        public Image[] Images { get; private set; } = [];

        /// <summary>
        /// Gets the image views created for each swapchain image.
        /// </summary>
        public ImageView[] ImageViews { get; private set; } = [];

        /// <summary>
        /// Gets the pixel format selected for the swapchain images.
        /// </summary>
        public Format ImageFormat { get; private set; }

        /// <summary>
        /// Gets the resolved render extent of the swapchain.
        /// </summary>
        public Extent2D Extent { get; private set; }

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
            logger.Info("VULKAN:Swapchain",
                "Building Vulkan swapchain."
            );

            CreateSwapchain(buildInfo);
            RetrieveSwapchainImages();
            CreateImageViews();

            logger.Info("VULKAN:Swapchain",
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
            logger.Debug("VULKAN:Swapchain",
                "Destroying Vulkan swapchain resources."
            );

            DestroyImageViews();
            DestroyHandle();

            logger.Info("VULKAN:Swapchain",
                "Vulkan swapchain destroyed."
            );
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
                    vkApi.DestroyImageView(vkDevice, ImageViews[i], null);
                    logger.Debug("VULKAN:Swapchain",
                        $"ImageView [{i}] destroyed."
                    );
                }
            }

            ImageViews = [];

            logger.Debug("VULKAN:Swapchain",
                "All image views destroyed."
            );
        }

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

            Handle = default;

            logger.Debug("VULKAN:Swapchain",
                "Destroyed Swapchain Handle"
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
            logger.Debug("VULKAN:Swapchain",
                "Creating native Vulkan swapchain."
            );

            // ═══ Select preferred surface format
            SurfaceFormatKHR selectedFormat = info.Formats[0];

            for (int i = 0; i < info.Formats.Length; i++)
            {
                if (info.Formats[i].Format == Format.B8G8R8A8Unorm &&
                    info.Formats[i].ColorSpace == ColorSpaceKHR.SpaceSrgbNonlinearKhr)
                {
                    selectedFormat = info.Formats[i];
                    break;
                }
            }

            ImageFormat = selectedFormat.Format;

            // ═══ Prefer MAILBOX presentation mode when available
            PresentModeKHR selectedPresentMode = PresentModeKHR.FifoKhr;

            for (int i = 0; i < info.PresentModes.Length; i++)
            {
                if (info.PresentModes[i] == PresentModeKHR.MailboxKhr)
                {
                    selectedPresentMode = PresentModeKHR.MailboxKhr;
                    break;
                }
            }

            logger.Debug("VULKAN:Swapchain",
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

            logger.Debug("VULKAN:Swapchain",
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
                    SType            = StructureType.SwapchainCreateInfoKhr,
                    Surface          = info.Surface,

                    MinImageCount    = imageCount,

                    ImageFormat      = selectedFormat.Format,
                    ImageColorSpace  = selectedFormat.ColorSpace,

                    ImageExtent      = extent,

                    ImageArrayLayers = 1,

                    ImageUsage       = ImageUsageFlags.ColorAttachmentBit,

                    // ═══ Use EXCLUSIVE when queues are identical
                    ImageSharingMode =
                    singleFamily
                        ? SharingMode.Exclusive
                        : SharingMode.Concurrent,

                    QueueFamilyIndexCount =
                    singleFamily
                        ? 0u
                        : 2u,

                    PQueueFamilyIndices =
                    singleFamily
                        ? null
                        : pQueueFamilies,

                    PreTransform   = caps.CurrentTransform,

                    CompositeAlpha = CompositeAlphaFlagsKHR.OpaqueBitKhr,

                    PresentMode    = selectedPresentMode,

                    Clipped        = Vk.True,

                    // ═══ Allow driver-side swapchain recycling
                    OldSwapchain = info.OldSwapchain
                };

                SwapchainKHR handle;

                Result result = khrSwapchain.CreateSwapchain(
                    vkDevice,
                    &createInfoKHR,
                    null,
                    &handle
                    );

                if (result != Result.Success)
                {
                    logger.Error("VULKAN:Swapchain",
                        $"Swapchain creation failed: {result}"
                    );

                    throw new InvalidOperationException(
                        $"Swapchain creation failed: {result}"
                    );
                }

                Handle = handle;
            }

            logger.Info("VULKAN:Swapchain",
                $"Created. Extent: {extent.Width}×{extent.Height} | Format: {selectedFormat.Format} | PresentMode: {selectedPresentMode} | Images: {imageCount}"
            );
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
            logger.Debug("VULKAN:Swapchain",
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
                logger.Error("VULKAN:Swapchain",
                    $"Failed to query swapchain image count: {countResult}"
                );

                throw new InvalidOperationException(
                    $"Failed to query swapchain image count: {countResult}"
                );
            }

            if (imageCount == 0)
            {
                logger.Error("VULKAN:Swapchain",
                    "Swapchain returned zero images."
                );

                throw new InvalidOperationException(
                    "Swapchain returned zero images."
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
                    logger.Error("VULKAN:Swapchain",
                        $"Failed to retrieve swapchain images: {retrieveResult}"
                    );

                    throw new InvalidOperationException(
                        $"Failed to retrieve swapchain images: {retrieveResult}"
                    );
                }
            }

            logger.Info("VULKAN:Swapchain",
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
            logger.Debug("VULKAN:Swapchain",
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
                    logger.Error("VULKAN:Swapchain",
                        $"Failed to create image view [{i}]: {result}"
                    );


                    throw new InvalidOperationException(
                        $"Failed to create image view [{i}]: {result}"
                    );
                }

                ImageViews[i] = imageView;

                logger.Debug("VULKAN:Swapchain",
                    $"Image view [{i}] created."
                );
            }

            logger.Info("VULKAN:Swapchain",
                $"Created {ImageViews.Length} image views."
            );
        }
    }
}
