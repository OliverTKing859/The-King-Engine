using Silk.NET.Vulkan;

using Silk.NET.Vulkan.Extensions.KHR;
using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VKSwapchain
{
    /// <summary>
    /// Manages the creation and lifetime of a Vulkan swapchain (<c>VkSwapchainKHR</c>).
    /// Selects optimal surface format, present mode, and image count for real-time rendering.
    /// </summary>
    public sealed unsafe class VulkanSwapchain : IDisposable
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
        private readonly uint graphicsQueueFamilyIndex;
        // ═══ Queue family index used for presentation
        private readonly uint presentQueueFamilyIndex;

        // ═══ Selected image format stored for image view creation
        private Format selectedImageFormat;
        // ═══ Resolved swapchain extent stored for external consumers
        private Extent2D selectedExtent;

        // ═══ Engine logger
        private readonly ILogger logger;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native <c>VkSwapchainKHR</c> handle.
        /// </summary>
        public SwapchainKHR Handle { get; private set; }

        /// <summary>
        /// Gets the swapchain images retrieved from the Vulkan driver.
        /// </summary>
        public Image[] Images { get; private set; } = [];

        /// <summary>
        /// Gets the image views created for each swapchain image.
        /// </summary>
        public ImageView[] ImageViews { get; private set; } = [];

        /// <summary>
        /// Gets the pixel format selected for the swapchain images.
        /// </summary>
        public Format ImageFormat => selectedImageFormat;

        /// <summary>
        /// Gets the resolved render extent of the swapchain.
        /// </summary>
        public Extent2D Extent => selectedExtent;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of <see cref="VulkanSwapchain"/> and creates the swapchain,
        /// retrieves swapchain images, and creates one image view per image.
        /// </summary>
        /// <param name="vkApi">The active <see cref="Vk"/> API entry point.</param>
        /// <param name="vkInstance">The Vulkan instance.</param>
        /// <param name="vkPhysicalDevice">The physical device for capability queries.</param>
        /// <param name="vkDevice">The logical device for swapchain creation.</param>
        /// <param name="vkSurface">The presentation surface.</param>
        /// <param name="graphicsQueueFamilyIndex">Queue family index for graphics.</param>
        /// <param name="presentQueueFamilyIndex">Queue family index for presentation.</param>
        /// <param name="logger">The engine logger.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when required extensions are missing, swapchain creation fails,
        /// image retrieval fails, or image view creation fails.
        /// </exception>
        public VulkanSwapchain(
            Vk             vkApi,
            Instance       vkInstance,
            PhysicalDevice vkPhysicalDevice,
            Device         vkDevice,
            SurfaceKHR     vkSurface,
            uint           graphicsQueueFamilyIndex,
            uint           presentQueueFamilyIndex,
            ILogger        logger
            )
        {
            this.vkApi                    = vkApi;
            this.vkInstance               = vkInstance;
            this.vkPhysicalDevice         = vkPhysicalDevice;
            this.vkDevice                 = vkDevice;
            this.vkSurface                = vkSurface;
            this.graphicsQueueFamilyIndex = graphicsQueueFamilyIndex;
            this.presentQueueFamilyIndex  = presentQueueFamilyIndex;
            this.logger                   = logger;

            if (!vkApi.TryGetDeviceExtension(vkInstance, vkDevice, out khrSwapchain!))
            {
                throw new InvalidOperationException("VK_KHR_swapchain not available.");
            }

            if (!vkApi.TryGetInstanceExtension(vkInstance, out KhrSurface khrSurfaceExt))
            {
                throw new InvalidOperationException("VK_KHR_surface extension is not available.");
            }

            khrSurface = khrSurfaceExt;

            CreateSwapchain();
            RetrieveSwapchainImages();
            CreateImageViews();

            logger.Info("VULKAN:Swapchain", "Vulkan Swapchain created successfully.");
        }

        private void CreateSwapchain()
        {
            // ═══ Query surface capabilities
            Result capResult = khrSurface.GetPhysicalDeviceSurfaceCapabilities(
                vkPhysicalDevice, vkSurface, out SurfaceCapabilitiesKHR capabilitiesKHR);

            if (capResult != Result.Success)
            {
                throw new InvalidOperationException($"Failed to query surface capabilities: {capResult}");
            }

            // ═══ Query available surface formats
            uint formatCount = 0;
            khrSurface.GetPhysicalDeviceSurfaceFormats(vkPhysicalDevice, vkSurface, ref formatCount, null);

            if (formatCount == 0)
            {
                throw new InvalidOperationException("No Vulkan surface formats available.");
            }

            SurfaceFormatKHR[] formatKHR = new SurfaceFormatKHR[formatCount];
            fixed (SurfaceFormatKHR* pFormatKHR = formatKHR)
                khrSurface.GetPhysicalDeviceSurfaceFormats(vkPhysicalDevice, vkSurface, ref formatCount, pFormatKHR);

            // ═══ Query available present modes
            uint presentModeCount = 0;
            khrSurface.GetPhysicalDeviceSurfacePresentModes(vkPhysicalDevice, vkSurface, ref presentModeCount, null);

            if (presentModeCount == 0)
            {
                throw new InvalidOperationException("No Vulkan present modes available.");
            }

            PresentModeKHR[] presentModes = new PresentModeKHR[presentModeCount];
            fixed (PresentModeKHR* pModes = presentModes)
                khrSurface.GetPhysicalDeviceSurfacePresentModes(vkPhysicalDevice, vkSurface, ref presentModeCount, pModes);

            // ═══ Select optimal surface format: prefer B8G8R8A8_UNORM + SRGB_NONLINEAR
            SurfaceFormatKHR selectedFormat = formatKHR[0];
            for (int i = 0; i < formatKHR.Length; i++)
            {
                if (formatKHR[i].Format == Format.B8G8R8A8Unorm &&
                    formatKHR[i].ColorSpace == ColorSpaceKHR.SpaceSrgbNonlinearKhr)
                {
                    selectedFormat = formatKHR[i];
                    break;
                }
            }

            // ═══ Persist selected format and extent for image view creation
            selectedImageFormat = selectedFormat.Format;

            logger.Info("VULKAN:Swapchain", $"Selected surface format: {selectedFormat.Format} | ColorSpace: {selectedFormat.ColorSpace}");

            // ═══ Select present mode: prefer MAILBOX, fallback to FIFO
            PresentModeKHR selectedPresentMode = PresentModeKHR.FifoKhr;
            for (int i = 0; i < presentModes.Length; i++)
            {
                if (presentModes[i] == PresentModeKHR.MailboxKhr)
                {
                    selectedPresentMode = PresentModeKHR.MailboxKhr;
                    break;
                }
            }

            logger.Info("VULKAN:Swapchain", $"Selected present mode: {selectedPresentMode}");

            // ═══ Resolve swapchain extent from surface capabilities
            Extent2D extent2D = capabilitiesKHR.CurrentExtent.Width != uint.MaxValue
                ? capabilitiesKHR.CurrentExtent
                : new Extent2D(
                    Math.Clamp(
                        capabilitiesKHR.CurrentExtent.Width,
                        capabilitiesKHR.MinImageExtent.Width,
                        capabilitiesKHR.MaxImageExtent.Width),
                    Math.Clamp(
                        capabilitiesKHR.CurrentExtent.Height,
                        capabilitiesKHR.MinImageExtent.Height,
                        capabilitiesKHR.MaxImageExtent.Height
                        )
                    );

            selectedExtent = extent2D;

            // ═══ Determine image count: minImageCount + 1, clamped to maxImageCount
            uint imageCount = capabilitiesKHR.MinImageCount + 1;
            if (capabilitiesKHR.MaxImageCount > 0 && imageCount > capabilitiesKHR.MaxImageCount)
                imageCount = capabilitiesKHR.MaxImageCount;

            logger.Info("VULKAN:Swapchain", $"Swapchain image count: {imageCount}");

            // ═══ Determine sharing mode based on queue family equality
            bool singleFamily = graphicsQueueFamilyIndex == presentQueueFamilyIndex;
            uint[] queueFamilyIndices = [graphicsQueueFamilyIndex, presentQueueFamilyIndex];

            fixed (uint* pQueueFamilyIndices = queueFamilyIndices)
            {
                SwapchainCreateInfoKHR createInfo = new()
                {
                    SType = StructureType.SwapchainCreateInfoKhr,
                    Surface = vkSurface,
                    MinImageCount = imageCount,
                    ImageFormat = selectedFormat.Format,
                    ImageColorSpace = selectedFormat.ColorSpace,
                    ImageExtent = extent2D,
                    ImageArrayLayers = 1,
                    ImageUsage = ImageUsageFlags.ColorAttachmentBit,

                    // ═══ EXCLUSIVE when queues are identical, CONCURRENT otherwise
                    ImageSharingMode      = singleFamily ? SharingMode.Exclusive : SharingMode.Concurrent,
                    QueueFamilyIndexCount = singleFamily ? 0u : 2u,
                    PQueueFamilyIndices   = singleFamily ? null : pQueueFamilyIndices,

                    PreTransform   = capabilitiesKHR.CurrentTransform,
                    CompositeAlpha = CompositeAlphaFlagsKHR.OpaqueBitKhr,
                    PresentMode    = selectedPresentMode,
                    Clipped        = Vk.True,
                    OldSwapchain   = default
                };

                SwapchainKHR swapchainKHR;
                Result result = khrSwapchain.CreateSwapchain(vkDevice, &createInfo, null, &swapchainKHR);

                if (result != Result.Success)
                {
                    throw new InvalidOperationException($"Swapchain creation failed: {result}");
                }

                Handle = swapchainKHR;
            }
        }

        // ════════════════════════════════════════════════════════════
        // IMAGE RETRIEVAL
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Retrieves all <c>VkImage</c> handles owned by the swapchain.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the driver returns no images or the query fails.
        /// </exception>
        private void RetrieveSwapchainImages()
        {
            // ═══ First call: query the actual image count allocated by the driver
            uint imageCount = 0;
            Result countResult = khrSwapchain.GetSwapchainImages(vkDevice, Handle, ref imageCount, null);

            if (countResult != Result.Success)
            {
                throw new InvalidOperationException($"Failed to query swapchain image count: {countResult}");
            }

            if (imageCount == 0)
            {
                throw new InvalidOperationException("Swapchain returned zero images.");
            }

            // ═══ Second call: fill the managed array with the image handles
            Images = new Image[imageCount];
            fixed (Image* pImages = Images)
            {
                Result retrieveResult = khrSwapchain.GetSwapchainImages(vkDevice, Handle, ref imageCount, pImages);

                if (retrieveResult != Result.Success)
                {
                    throw new InvalidOperationException($"Failed to retrieve swapchain images: {retrieveResult}");
                }
            }

            logger.Info("VULKAN:Swapchain", $"Retrieved {imageCount} swapchain images. Format: {selectedImageFormat}");
        }

        // ════════════════════════════════════════════════════════════
        // IMAGE VIEW CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates one <c>VkImageView</c> per swapchain image with 2D view type,
        /// identity component swizzles, and a color subresource range.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when any image view creation call fails.
        /// </exception>
        private void CreateImageViews()
        {
            ImageViews = new ImageView[Images.Length];

            for (int i = 0; i < Images.Length; i++)
            {
                ImageViewCreateInfo createInfo = new()
                {
                    SType    = StructureType.ImageViewCreateInfo,
                    Image    = Images[i],
                    ViewType = ImageViewType.Type2D,
                    Format   = selectedImageFormat,

                    // ═══ Identity swizzle for all channels
                    Components = new ComponentMapping
                    {
                        R = ComponentSwizzle.Identity,
                        G = ComponentSwizzle.Identity,
                        B = ComponentSwizzle.Identity,
                        A = ComponentSwizzle.Identity
                    },

                    // ═══ Single mip level, single array layer, color aspect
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
                Result result = vkApi.CreateImageView(vkDevice, &createInfo, null, &imageView);

                if (result != Result.Success)
                {
                    throw new InvalidOperationException($"Failed to create image view [{i}]: {result}");
                }

                ImageViews[i] = imageView;

                logger.Debug("VULKAN:Swapchain", $"Image view [{i}] created. Format: {selectedImageFormat}");
            }

            logger.Info("VULKAN:Swapchain", $"Created {ImageViews.Length} image views.");
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed)
                return;
            
            // ═══ Destroy image views before the swapchain that owns the images
            for (int i = 0; i < ImageViews.Length; i++)
            {
                if (ImageViews[i].Handle != 0)
                {
                    vkApi.DestroyImageView(vkDevice, ImageViews[i], null);
                    logger.Debug("VULKAN:Swapchain", $"Image view [{i}] destroyed.");
                }
            }

            if (Handle.Handle != 0)
            {
                khrSwapchain.DestroySwapchain(vkDevice, Handle, null);
            }

            isDisposed = true;

            logger.Debug("VULKAN:Swapchain", "Vulkan Swapchain destroyed.");
        }
    }
}
