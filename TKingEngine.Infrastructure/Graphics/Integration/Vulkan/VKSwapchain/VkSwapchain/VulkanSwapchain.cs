using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPasses.VkRenderPass;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkFrameBuffer;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkSwapchainManager;

using VkDeviceHandle = Silk.NET.Vulkan.Device;
using VkImageHandle  = Silk.NET.Vulkan.Image;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkSwapchain
{
    /// <summary>
    ///     🌋 <b>Vulkan swapchain resource node</b> responsible for owning the native
    ///     <c>VkSwapchainKHR</c> handle and its associated image resources.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="VulkanSwapchain"/> encapsulates the GPU resources directly
    ///         associated with a Vulkan swapchain:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🌋 <i>Native <c>VkSwapchainKHR</c> handle.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🖼️ <i>Swapchain images retrieved from the Vulkan driver.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🔎 <i>Image views created for swapchain images.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🛣️ <i>Render pass and framebuffer resources derived from the swapchain configuration.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         The class does <b>not</b> manage swapchain recreation timing,
    ///         resize detection, or external lifecycle orchestration.
    ///         These responsibilities belong to <see cref="VulkanSwapchainManager"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 Related components:
    ///         <seealso cref="VulkanSwapchainManager"/>
    ///         <seealso cref="VulkanRenderPass"/>
    ///         <seealso cref="VulkanFrameBuffer"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanSwapchain
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger instance used for Vulkan swapchain diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category assigned to Vulkan operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging context identifying swapchain related messages.</i></summary>
        private static readonly string      LogContext = "Swapchain";

        /// <summary>🛠️ <i>Silk.NET Vulkan API entry point used for native operations.</i></summary>
        private readonly Vk     _vkApi;
        /// <summary>🔌 <i>Logical Vulkan device used for resource ownership and destruction.</i></summary>
        private readonly VkDeviceHandle _vkDevice;

        /// <summary>🪢 <i>VK_KHR_swapchain extension wrapper used for swapchain operations.</i></summary>
        private readonly KhrSwapchain _khrSwapchain;

        /// <summary>⛓️ <i>Native Vulkan swapchain handle owned by this resource.</i></summary>
        private SwapchainKHR _handle;
        /// <summary>📦 <i>Immutable configuration snapshot used during swapchain creation.</i></summary>
        private SwapchainBuildInfo _buildInfo;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⛓️ Native Vulkan swapchain handle owned by this instance.</summary>
        public SwapchainKHR Handle => _handle;

        /// <summary>🖼️ Swapchain images retrieved from the Vulkan driver.</summary>
        public VkImageHandle[] Images      { get; private set; } = [];
        /// <summary>🔎 Image views created for each swapchain image.</summary>
        public ImageView[] ImageViews  { get; private set; } = [];
        /// <summary>🎨 Selected pixel format used by swapchain images.</summary>
        public Format      ImageFormat { get; private set; }

        /// <summary>📋 Resolved rendering extent of the swapchain.</summary>
        public Extent2D Extent { get; private set; }

        /// <summary>🛣️ Render pass created from the current swapchain image format.</summary>
        public VulkanRenderPass?  RenderPass { get; private set; }

        /// <summary>🖌️ Framebuffer resources created for the current swapchain images.</summary>
        public VulkanFrameBuffer? FrameBuffer { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new <see cref="VulkanSwapchain"/> resource node with the
        ///     required Vulkan API dependencies and diagnostic services.
        /// </summary>
        /// <param name="vkApi">🛠️ Vulkan API entry point used for native resource operations.</param>
        /// <param name="vkDevice">🔌 Logical Vulkan device owning created resources.</param>
        /// <param name="khrSwapchain">🪢 Vulkan swapchain extension wrapper.</param>
        /// <param name="logger">🖨️ Engine logger used for diagnostics.</param>
        public VulkanSwapchain(
            Vk           vkApi,
            VkDeviceHandle vkDevice,
            KhrSwapchain khrSwapchain,
            ILogger      logger
            )
        {
            this._vkApi        = vkApi;
            this._vkDevice     = vkDevice;
            this._khrSwapchain = khrSwapchain;
            this._logger       = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Builds the Vulkan swapchain resource and creates all dependent
        ///     image-based resources.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Passed as a readonly reference (<c>in</c>) so higher-level managers
        ///         can safely provide immutable configuration without
        ///         exposing long-lived GPU resource ownership.
        ///     </para>
        ///
        ///     <para>
        ///         This method is controlled externally by
        ///         <see cref="VulkanSwapchainManager"/>.
        ///     </para>
        /// </remarks>
        /// <param name="buildInfo">📦 Immutable configuration container whose own fields cannot be reassigned after construction. Referenced arrays are treated as read-only by convention.</param>
        internal void Build(in SwapchainBuildInfo buildInfo)
        {
            this._buildInfo = buildInfo;

            _logger.Info(
                LogCategory,
                LogContext,
                "Building Vulkan swapchain."
            );

            CreateSwapchain(buildInfo);
            RetrieveSwapchainImages();
            CreateImageViews();
            CreateRenderPass();
            CreateFrameBuffer();

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Built | Extent: {Extent.Width}x{Extent.Height} | Format: {ImageFormat}"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DESTROY PARTIAL
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys all Vulkan resources owned by this swapchain instance.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Releases framebuffer, render pass, image views, and the native
        ///         swapchain handle before resetting internal state.
        ///     </para>
        ///
        ///     <para>
        ///         This method is controlled externally by
        ///         <see cref="VulkanSwapchainManager"/>.
        ///     </para>
        /// </remarks>
        internal void Destroy()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Destroying Vulkan swapchain resources."
            );

            DestroyFrameBuffer();
            DestroyRenderPass();
            DestroyImageViews();
            DestroyHandle();
            ResetState();

            _logger.Info(
                LogCategory,
                LogContext,
                "Vulkan swapchain destroyed."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE — SWAPCHAIN CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⛓️ Creates the native Vulkan swapchain handle.</summary>
        /// <param name="info">📦 Immutable swapchain creation configuration.</param>
        /// <exception cref="InvalidOperationException">Thrown when swapchain creation fails.</exception>
        private void CreateSwapchain(in SwapchainBuildInfo info)
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Creating native Vulkan swapchain."
            );

            // ═══ Select preferred surface format
            SurfaceFormatKHR selectedFormat = ChooseSurfaceFormat(info.Formats);
            ImageFormat = selectedFormat.Format;

            // ═══ Prefer MAILBOX presentation mode when available
            PresentModeKHR selectedPresentMode = ChoosePresentMode(info.PresentModes, info.VSync);

            _logger.Debug(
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

            _logger.Debug(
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

                Result result = _khrSwapchain.CreateSwapchain(
                    _vkDevice,
                    &createInfoKHR,
                    null,
                    out _handle
                );

                if (result != Result.Success)
                {
                    _logger.Error(
                        LogCategory,
                        LogContext,
                        $"Swapchain creation failed: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Swapchain creation failed: {result}"
                    );
                }
            }

            _logger.Info(LogCategory, LogContext,
                $"DIAGNOSTIC SWAPCHAIN CONFIG | Extent={extent.Width}×{extent.Height} | " +
                $"Format: {selectedFormat.Format} | " +
                $"PresentMode: {selectedPresentMode} | " +
                $"RequestedImages={imageCount} | " +
                $"MinImageCount={caps.MinImageCount} | MaxImageCount={caps.MaxImageCount} | " +
                $"VSync={info.VSync}"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE — CHOOSE SURFACE FORMAT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎨 Selects the preferred surface format from the formats supported by the
        ///     presentation surface.
        /// </summary>
        /// <remarks>
        ///     The selection prioritizes the engine's preferred SDR format before
        ///     falling back to other compatible formats when necessary.
        /// </remarks>
        /// <param name="formats">🎨 Available surface formats reported by the Vulkan driver.</param>
        /// <returns>🎨 The selected surface format.</returns>
        private static SurfaceFormatKHR ChooseSurfaceFormat(SurfaceFormatKHR[] formats)
        {
            // ════════════════════════════════════════════════════════════════════════════════
            // PRIORITY 1 — Ideal format (standard modern swapchain)
            // ════════════════════════════════════════════════════════════════════════════════
            for (int i = 0; i < formats.Length; i++)
            {
                var f = formats[i];
                if (f.Format == Format.B8G8R8A8Unorm &&
                    f.ColorSpace == ColorSpaceKHR.SpaceSrgbNonlinearKhr)
                {
                    return f;
                }
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // PRIORITY 2 — Alternative SRGB formats
            // ════════════════════════════════════════════════════════════════════════════════
            for (int i = 0; i < formats.Length; i++)
            {
                var f = formats[i];
                if (f.ColorSpace == ColorSpaceKHR.SpaceSrgbNonlinearKhr)
                {
                    return f;
                }
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // PRIORITY 3 — Fallback: just pick first available format
            // ════════════════════════════════════════════════════════════════════════════════
            return formats[0];
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE — CHOOSE SURFACE FORMAT WITH HDR 🌞
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎨 Selects the preferred surface format with HDR support when available.
        /// </summary>
        /// <remarks>
        ///     HDR-compatible formats are preferred when supported by the presentation
        ///     surface. Otherwise, the selection falls back to the standard SDR format
        ///     selection implemented by <see cref="ChooseSurfaceFormat"/>.
        /// </remarks>
        /// <param name="formats">🎨 Available surface formats reported by the Vulkan driver.</param>
        /// <returns>🎨 The selected HDR or fallback surface format.</returns>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE — CHOOSE PRESENT MODES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⛓️ Selects the preferred presentation mode for the swapchain.
        /// </summary>
        /// <remarks>
        ///     The selection prioritizes lower-latency presentation modes before
        ///     falling back to the Vulkan-guaranteed presentation mode when required.
        /// </remarks>
        /// <param name="modes">⛓️ Presentation modes supported by the presentation surface.</param>
        /// <returns>⛓️ The selected presentation mode.</returns>
        private static PresentModeKHR ChoosePresentMode(PresentModeKHR[] modes, bool vSync)
        {
            if (vSync)
            {
                for (int i = 0; i < modes.Length; i++)
                {
                    if (modes[i] == PresentModeKHR.MailboxKhr)
                        return modes[i];
                }

                return PresentModeKHR.FifoKhr;
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // PRIORITY 1 — Tearing-capable low-latency presentation
            // ════════════════════════════════════════════════════════════════════════════════
            for (int i = 0; i < modes.Length; i++)
            {
                if (modes[i] == PresentModeKHR.ImmediateKhr)
                    return modes[i];
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // PRIORITY 2 — Low-latency synchronized fallback
            // ════════════════════════════════════════════════════════════════════════════════
            for (int i = 0; i < modes.Length; i++)
            {
                if (modes[i] == PresentModeKHR.MailboxKhr)
                    return modes[i];
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // PRIORITY 3 — Guaranteed Vulkan baseline
            // ════════════════════════════════════════════════════════════════════════════════
            return PresentModeKHR.FifoKhr;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE — IMAGE RETRIEVAL
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖼️ Retrieves swapchain image handles from the Vulkan driver.</summary>
        /// <exception cref="InvalidOperationException">Thrown when image retrieval fails.</exception>
        private void RetrieveSwapchainImages()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Retrieving swapchain images."
            );

            // ═══ First query retrieves image count
            uint imageCount = 0;

            Result countResult = _khrSwapchain.GetSwapchainImages(
                _vkDevice,
                Handle,
                ref imageCount,
                null
                );

            if (countResult != Result.Success)
            {
                _logger.Error(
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
                _logger.Error(
                    LogCategory,
                    LogContext,
                    "Swapchain returned zero images."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Swapchain returned zero images."
                );
            }

            // ═══ Allocate managed image array
            Images = new VkImageHandle[imageCount];

            fixed (VkImageHandle* pImages = Images)
            {
                // ═══ Second query retrieves image handles
                Result retrieveResult = _khrSwapchain.GetSwapchainImages(
                    _vkDevice,
                    Handle,
                    ref imageCount,
                    pImages
                    );

                if (retrieveResult != Result.Success)
                {
                    _logger.Error(
                        LogCategory,
                        LogContext,
                        $"Failed to retrieve swapchain images: {retrieveResult}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Failed to retrieve swapchain images: {retrieveResult}"
                    );
                }
            }

            _logger.Info(
                LogCategory,
                LogContext,
                $"DIAGNOSTIC SWAPCHAIN IMAGES | ActualImageCount={Images.Length}"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE — IMAGE VIEW CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔎 Creates image views for all owned swapchain images.</summary>
        /// <exception cref="InvalidOperationException">Thrown when image view creation fails.</exception>
        private void CreateImageViews()
        {
            _logger.Debug(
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

                Result result = _vkApi.CreateImageView(
                    _vkDevice,
                    &createInfo,
                    null,
                    &imageView
                    );

                if (result != Result.Success)
                {
                    _logger.Error(
                        LogCategory,
                        LogContext,
                        $"Failed to create image view [{i}]: {result}"
                    );


                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Failed to create image view [{i}]: {result}"
                    );
                }

                ImageViews[i] = imageView;

                _logger.Trace(
                    LogCategory,
                    LogContext,
                    $"Image view [{i}] created."
                );
            }

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Created {ImageViews.Length} image views."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE — RENDER PASS CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🛣️ Creates the render pass based on the current swapchain format.</summary>
        private void CreateRenderPass()
        {
            RenderPass = new VulkanRenderPass(
                _vkApi,
                _vkDevice,
                ImageFormat,
                _logger
            );

            _logger.Debug(
                LogCategory,
                LogContext,
                "Render pass create."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE — FRAME BUFFER CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖌️ Creates framebuffer resources for the current swapchain images.</summary>
        private void CreateFrameBuffer()
        {
            FrameBuffer = new VulkanFrameBuffer(
                _vkApi,
                _vkDevice,
                RenderPass!.Handle,
                ImageViews,
                Extent,
                _logger
            );

            _logger.Debug(
                LogCategory,
                LogContext,
                "Framebuffers created."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE — DESTROY HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys framebuffer resources owned by this swapchain.
        /// </summary>
        internal void DestroyFrameBuffer()
        {
            FrameBuffer?.Dispose();
            FrameBuffer = null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DESTROY RENDERPASS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys the render pass resource owned by this swapchain.
        /// </summary>
        internal void DestroyRenderPass()
        {
            RenderPass?.Dispose();
            RenderPass = null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DESTROY IMAGE VIEWS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys all image views created for swapchain images.
        /// </summary>
        /// <remarks>
        ///     The native swapchain handle remains alive until
        ///     <see cref="DestroyHandle"/> is called.
        /// </remarks>
        internal void DestroyImageViews()
        {
            // ═══ Destroy all Vulkan image view handles
            for (int i = 0; i < ImageViews.Length; i++)
            {
                if (ImageViews[i].Handle != 0)
                {
                    _vkApi.DestroyImageView(
                        _vkDevice,
                        ImageViews[i],
                        null
                    );

                    _logger.Trace(
                        LogCategory,
                        LogContext,
                        $"ImageView [{i}] destroyed."
                    );
                }
            }

            ImageViews = [];

            _logger.Debug(
                LogCategory,
                LogContext,
                "All image views destroyed."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DESTROY HANDLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys the native <c>VkSwapchainKHR</c> handle.
        /// </summary>
        internal void DestroyHandle()
        {
            // ═══ Prevent duplicate destruction
            if (Handle.Handle == 0)
                return;

            _khrSwapchain.DestroySwapchain(
                _vkDevice,
                Handle,
                null
                );

            _handle = default;

            _logger.Debug(
                LogCategory,
                LogContext,
                "Destroyed Swapchain Handle"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET STATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Resets all managed resource state after destruction.
        /// </summary>
        private void ResetState()
        {
            Images      = [];
            ImageViews  = [];
            ImageFormat = default;
            Extent      = default;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // 🧠 ARCHITECTURE — GPU RESOURCE NODE SYSTEM (TODO)
        // ════════════════════════════════════════════════════════════════════════════════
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
        // ════════════════════════════════════════════════════════════════════════════════
    }
}
