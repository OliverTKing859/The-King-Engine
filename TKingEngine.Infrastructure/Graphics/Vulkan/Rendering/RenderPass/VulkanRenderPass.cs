using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Rendering.RenderPass
{
    /// <summary>
    /// Creates and manages the native Vulkan render pass (<c>VkRenderPass</c>).
    /// Defines attachment descriptions, subpasses, and synchronization dependencies
    /// required for swapchain rendering.
    /// 
    /// This class owns ONLY the Vulkan render pass handle.
    /// Lifecycle orchestration is handled externally by the render system or swapchain manager.
    /// </summary>
    public sealed unsafe class VulkanRenderPass : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;
        // ═══ Logical device for swapchain creation
        private readonly Device vkDevice;

        // ═══ Engine logger
        private readonly ILogger logger;

        // ═══ Disposal guard — prevents double-free of the VkRenderPass handle
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native <c>VkRenderPass</c> handle owned by this instance.
        /// Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public Silk.NET.Vulkan.RenderPass Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of <see cref="VulkanRenderPass"/>
        /// and creates the native <c>VkRenderPass</c>.
        /// </summary>
        /// <param name="vkApi">
        /// The Vulkan API entry point.
        /// </param>
        /// <param name="vkDevice">
        /// The logical Vulkan device used for render pass creation.
        /// </param>
        /// <param name="swapchainImageFormat">
        /// The swapchain image format used for the color attachment.
        /// </param>
        /// <param name="logger">
        /// The engine logger.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when Vulkan render pass creation fails.
        /// </exception>
        public VulkanRenderPass(
            Vk vkApi,
            Device vkDevice,
            Format swapchainImageFormat,
            ILogger logger
            )
        {
            this.vkApi    = vkApi;
            this.vkDevice = vkDevice;
            this.logger   = logger;

            CreateRenderPass(swapchainImageFormat);

            logger.Info("VULKAN:RenderPass",
                "Vulkan Render pass created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // RENDER PASS CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates the Vulkan render pass with:
        /// <list type="bullet">
        /// <item>
        /// <description>
        /// One color attachment targeting the swapchain.
        /// </description>
        /// </item>
        /// <item>
        /// <description>
        /// One graphics subpass.
        /// </description>
        /// </item>
        /// <item>
        /// <description>
        /// One external dependency for presentation synchronization.
        /// </description>
        /// </item>
        /// </list>
        /// </summary>
        /// <param name="swapchainImageFormat">
        /// The image format used by the swapchain color attachment.
        /// </param>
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

            // ════════════════════════════════════════════════════════
            // STEP 1 — COLOR ATTACHMENT DESCRIPTION
            // ════════════════════════════════════════════════════════
            AttachmentDescription colorAttachment = new()
            {
                // ═══ Match the swapchain image format exactly
                Format = swapchainImageFormat,
                // ═══ No multisampling — one sample per pixel
                Samples = SampleCountFlags.Count1Bit,

                // ═══ Color data: clear on load, keep on store
                LoadOp  = AttachmentLoadOp.Clear,
                StoreOp = AttachmentStoreOp.Store,

                // ═══ Stencil data: not used, driver may discard
                StencilLoadOp  = AttachmentLoadOp.DontCare,
                StencilStoreOp = AttachmentStoreOp.DontCare,

                // ═══ Layout transitions managed by this render pass
                InitialLayout = ImageLayout.Undefined,
                FinalLayout   = ImageLayout.PresentSrcKhr
            };

            // ════════════════════════════════════════════════════════
            // STEP 2 — COLOR ATTACHMENT REFERENCE
            // ════════════════════════════════════════════════════════
            AttachmentReference colorAttachmentRef = new()
            {
                // ═══ Index into the attachment descriptions array (= colorAttachment)
                Attachment = 0,
                // ═══ Optimal layout for color writes inside the subpass
                Layout = ImageLayout.ColorAttachmentOptimal
            };

            // ════════════════════════════════════════════════════════
            // STEP 3 — SUBPASS DESCRIPTION
            // ════════════════════════════════════════════════════════
            SubpassDescription subpass = new()
            {
                // ═══ This subpass belongs to the graphics pipeline
                PipelineBindPoint = PipelineBindPoint.Graphics,

                // ═══ Attach the single color reference defined above
                ColorAttachmentCount = 1,
                PColorAttachments    = &colorAttachmentRef

                // ═══ Future:
                // ═══ PDepthStencilAttachment, PResolveAttachments, etc.
            };

            // ════════════════════════════════════════════════════════
            // STEP 4 — SUBPASS DEPENDENCY
            // ════════════════════════════════════════════════════════
            SubpassDependency dependency = new()
            {
                // ═══ Operations outside the render pass (e.g. the presentation engine releasing the image)
                SrcSubpass = Vk.SubpassExternal,
                // ═══ Our single graphics subpass
                DstSubpass = 0,

                // ═══ Wait at the stage where the swapchain image transitions from PresentSrc.
                SrcStageMask = PipelineStageFlags.ColorAttachmentOutputBit,
                // ═══ The subpass begins writing here.
                DstStageMask = PipelineStageFlags.ColorAttachmentOutputBit,

                // ═══ No prior write access needs to be visible.
                SrcAccessMask = AccessFlags.None,
                // ═══ The subpass will write colour data.
                // ═══ Vulkan must flush/invalidate caches accordingly.
                DstAccessMask = AccessFlags.ColorAttachmentWriteBit
            };

            // ════════════════════════════════════════════════════════
            // STEP 5 — RENDER PASS CREATE INFO
            // ════════════════════════════════════════════════════════
            AttachmentDescription* pColorAttachment = &colorAttachment;

            RenderPassCreateInfo renderPassCreateInfo = new()
            {
                SType = StructureType.RenderPassCreateInfo,

                // ═══ Attachment descriptions
                AttachmentCount = 1,
                PAttachments    = pColorAttachment,

                // ═══ Subpass descriptions
                SubpassCount = 1,
                PSubpasses   = &subpass,

                // ═══ Subpass dependencies
                DependencyCount = 1,
                PDependencies   = &dependency
            };

            Silk.NET.Vulkan.RenderPass renderPass;
            Result result = vkApi.CreateRenderPass(vkDevice, &renderPassCreateInfo, null, &renderPass);

            if (result != Result.Success)
            {
                logger.Error("VULKAN:RenderPass",
                    $"Failed to create render pass. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"Failed to create Vulkan render pass. Vulkan result: {result}"
                );
            }

            Handle = renderPass;

            logger.Debug("VULKAN:RenderPass",
                $"VkRenderPass created | Format: {swapchainImageFormat}"
            );
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed)
                return;

            // ═══ Destroy the render pass only when the handle is valid
            if (Handle.Handle != 0)
            {
                vkApi.DestroyRenderPass(vkDevice, Handle, null);

                // ═══ Reset handle to zero so callers can detect the invalid state
                Handle = default;
            }

            isDisposed = true;

            logger.Debug("VULKAN:RenderPass",
                "Destroyed Vulkan render pass."
            );
        }
    }
}
