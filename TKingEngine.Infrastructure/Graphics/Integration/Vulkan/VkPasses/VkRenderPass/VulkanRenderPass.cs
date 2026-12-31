using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPasses.VkRenderPass
{
    /// <summary>
    ///     🛣️ <b>Native Vulkan render pass wrapper</b> responsible for describing the rendering workflow and managing the underlying <c>VkRenderPass</c> handle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Encapsulates the creation of Vulkan attachment descriptions,
    ///         layout transitions, subpass definitions,
    ///         and synchronization dependencies required for swapchain rendering.
    ///     </para>
    ///     <para>
    ///         The internal initialization pipeline consists of five explicit setup steps:
    ///         <list type="number">
    ///             <item>
    ///                 <term>Color Attachment Description</term>
    ///                 <description>🌈 <i>Defines format, sample counts, clear/store load operations, and presentation layout transitions.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Color Attachment Reference</term>
    ///                 <description>📍 <i>Maps the attachment index to optimal subpass color write layout.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Subpass Description</term>
    ///                 <description>🐍 <i>Binds the attachment references to the graphics pipeline stage.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Subpass Dependency</term>
    ///                 <description>🚧 <i>Configures pipeline stage and memory access masks for swapchain presentation synchronization.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Render Pass Creation</term>
    ///                 <description>🏗️ <i>Submits create info to the logical Vulkan device and allocates the native handle.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ <i>This class owns <b>ONLY</b> the native <see cref="Handle"/> and does not manage swapchain or framebuffers lifecycle.</i>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IDisposable"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanRenderPass : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext = "RenderPass";

        /// <summary>🛠️ <i>Silk.NET Vulkan API function table reference.</i></summary>
        private readonly Vk     _vkApi;

        /// <summary>🔌 <i>Logical Vulkan device reference used for handle management.</i></summary>
        private readonly Silk.NET.Vulkan.Device _vkDevice;

        /// <summary>🔽 <i>Disposal guard tracking handle lifecycle state.</i></summary>
        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛣️ Gets the native Vulkan render pass handle owned by this instance.
        /// </summary>
        /// <value>
        ///     The underlying Vulkan <see cref="RenderPass"/> handle, or <c>default</c> if disposed.
        /// </value>
        public RenderPass Handle { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Immediately invokes <see cref="CreateRenderPass"/> to allocate the native <c>VkRenderPass</c> handle using the provided swapchain image format.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Immediately constructs the native <c>VkRenderPass</c> handle using the provided swapchain image format.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>The primary Vulkan API entry point.</i></param>
        /// <param name="vkDevice">🔌 <i>The logical Vulkan device used to allocate native resources.</i></param>
        /// <param name="swapchainImageFormat">⛓️ <i>The target swapchain image format for color attachments.</i></param>
        /// <param name="logger">🖨️ <i>Engine logging system for operational diagnostics.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the Vulkan API fails to create the native render pass handle.
        /// </exception>
        public VulkanRenderPass(
            Vk                     vkApi,
            Silk.NET.Vulkan.Device vkDevice,
            Format                 swapchainImageFormat,
            ILogger                logger
            )
        {
            this._vkApi    = vkApi;
            this._vkDevice = vkDevice;
            this._logger   = logger;

            CreateRenderPass(swapchainImageFormat);

            logger.Debug(
                LogCategory,
                LogContext,
                "Vulkan Render pass created successfully."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys the owned native <c>VkRenderPass</c> object
        ///     and releases the Vulkan resource associated with this wrapper.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Guarantees idempotent destruction of the native handle to prevent double-free conditions.
        ///         Resets <see cref="Handle"/> to <c>default</c> upon completion.
        ///     </para>
        /// </remarks>
        public void Dispose()
        {
            if (_isDisposed)
                return;

            // ═══ Destroy the render pass only when the handle is valid
            if (Handle.Handle != 0)
            {
                _vkApi.DestroyRenderPass(
                    _vkDevice,
                    Handle,
                    null
                    );

                // ═══ Reset handle to zero so callers can detect the invalid state
                Handle = default;
            }

            _isDisposed = true;

            _logger.Debug(
                LogCategory,
                LogContext,
                "Destroyed Vulkan render pass."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER PASS CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Configures attachment descriptions, subpasses, and dependencies to construct the native <c>VkRenderPass</c>.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Builds a single-subpass render pass containing one color attachment
        ///         configured for direct rendering to swapchain images.
        ///         The current implementation intentionally omits depth,
        ///         resolve attachments and multisampling.
        ///     </para>
        /// </remarks>
        /// <param name="swapchainImageFormat">⛓️ <i>The color attachment image format matching the swapchain.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when <see cref="Vk.CreateRenderPass"/> returns a non-success Vulkan result code.
        /// </exception>
        private void CreateRenderPass(Format swapchainImageFormat)
        {
            // ═══ TODO:
            // ═══ Add depth attachment support

            // ═══ TODO:
            // ═══ Add multisampling (MSAA) support

            // ═══ TODO:
            // ═══ Add resolve attachment support

            // ═══ TODO:
            // ═══ Support multiple subpasses

            // ═══ TODO:
            // ═══ Support deferred rendering pipeline

            // ═══ TODO:
            // ═══ Support HDR render targets

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 1 — COLOR ATTACHMENT DESCRIPTION
            // ════════════════════════════════════════════════════════════════════════════════
            AttachmentDescription colorAttachment = new()
            {
                // ═══ Match the swapchain image format exactly
                Format         = swapchainImageFormat,
                // ═══ No multisampling — one sample per pixel
                Samples        = SampleCountFlags.Count1Bit,

                // ═══ Color data: clear on load, keep on store
                LoadOp         = AttachmentLoadOp.Clear,
                StoreOp        = AttachmentStoreOp.Store,

                // ═══ Stencil data: not used, driver may discard
                StencilLoadOp  = AttachmentLoadOp.DontCare,
                StencilStoreOp = AttachmentStoreOp.DontCare,

                // ═══ Layout transitions managed by this render pass
                InitialLayout  = ImageLayout.Undefined,
                FinalLayout    = ImageLayout.PresentSrcKhr
            };

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 2 — COLOR ATTACHMENT REFERENCE
            // ════════════════════════════════════════════════════════════════════════════════
            AttachmentReference colorAttachmentRef = new()
            {
                // ═══ Index into the attachment descriptions array (= colorAttachment)
                Attachment = 0,
                // ═══ Optimal layout for color writes inside the subpass
                Layout     = ImageLayout.ColorAttachmentOptimal
            };

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 3 — SUBPASS DESCRIPTION
            // ════════════════════════════════════════════════════════════════════════════════
            SubpassDescription subpass = new()
            {
                // ═══ This subpass belongs to the graphics pipeline
                PipelineBindPoint    = PipelineBindPoint.Graphics,

                // ═══ Attach the single color reference defined above
                ColorAttachmentCount = 1,
                PColorAttachments    = &colorAttachmentRef

                // ═══ Future:
                // ═══ PDepthStencilAttachment, PResolveAttachments, etc.
            };

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 4 — SUBPASS DEPENDENCY
            // ════════════════════════════════════════════════════════════════════════════════
            SubpassDependency dependency = new()
            {
                // ═══ Operations outside the render pass (e.g. the presentation engine releasing the image)
                SrcSubpass    = Vk.SubpassExternal,
                // ═══ Our single graphics subpass
                DstSubpass    = 0,

                // ═══ Wait at the stage where the swapchain image transitions from PresentSrc.
                SrcStageMask  = PipelineStageFlags.ColorAttachmentOutputBit,
                // ═══ The subpass begins writing here.
                DstStageMask  = PipelineStageFlags.ColorAttachmentOutputBit,

                // ═══ No prior write access needs to be visible.
                SrcAccessMask = AccessFlags.None,
                // ═══ The subpass will write colour data.
                // ═══ Vulkan must flush/invalidate caches accordingly.
                DstAccessMask = AccessFlags.ColorAttachmentWriteBit
            };

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 5 — RENDER PASS CREATE INFO
            // ════════════════════════════════════════════════════════════════════════════════
            RenderPassCreateInfo renderPassCreateInfo = new()
            {
                SType           = StructureType.RenderPassCreateInfo,

                // ═══ Attachment descriptions
                AttachmentCount = 1,
                PAttachments    = &colorAttachment,

                // ═══ Subpass descriptions
                SubpassCount    = 1,
                PSubpasses      = &subpass,

                // ═══ Subpass dependencies
                DependencyCount = 1,
                PDependencies   = &dependency
            };

            RenderPass renderPass;

            Result result = _vkApi.CreateRenderPass(
                _vkDevice,
                &renderPassCreateInfo,
                null,
                &renderPass
                );

            if (result != Result.Success)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create render pass. Vulkan result: {result}"
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create Vulkan render pass. Vulkan result: {result}"
                    );
            }

            Handle = renderPass;

            _logger.Debug(
                LogCategory,
                LogContext,
                $"VkRenderPass created | Format: {swapchainImageFormat}"
                );
        }
    }
}
