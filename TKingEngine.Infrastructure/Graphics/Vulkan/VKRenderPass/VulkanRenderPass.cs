using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VKRenderPass
{
    /// <summary>
    /// Creates and manages the native Vulkan render pass (<c>VkRenderPass</c>).
    /// Defines attachment descriptions, subpass layouts, and subpass dependencies
    /// required to drive the GPU through a single color-output render pass.
    /// Implements <see cref="IDisposable"/> to release the handle when no longer needed.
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
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native <c>VkRenderPass</c> handle owned by this instance.
        /// Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public RenderPass Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of <see cref="VulkanRenderPass"/>, creates the
        /// <c>VkRenderPass</c> with a single color attachment configured for
        /// swapchain presentation, and logs the result.
        /// </summary>
        /// <param name="vkApi">The Silk.NET Vulkan API entry point.</param>
        /// <param name="vkDevice">The logical device used for render pass creation.</param>
        /// <param name="swapchainImageFormat">
        /// The pixel format of the swapchain images; used as the color attachment format.
        /// </param>
        /// <param name="logger">The engine logger used for diagnostics.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="vkApi"/> or <paramref name="logger"/> is null.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when Vulkan reports a failure during render pass creation.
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

            logger.Info("VULKAN:RenderPass", "Vulkan Render pass created successfully.");
        }

        // ════════════════════════════════════════════════════════════
        // RENDER PASS CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Builds the <c>VkRenderPass</c> from a single color attachment, one graphics
        /// subpass, and one external subpass dependency that synchronises the
        /// presentation-engine → color-attachment-output pipeline transition.
        /// </summary>
        /// <param name="swapchainImageFormat">
        /// Pixel format forwarded into <see cref="AttachmentDescription.Format"/>.
        /// </param>
        private void CreateRenderPass(Format swapchainImageFormat)
        {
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

            RenderPassCreateInfo renderPassInfo = new()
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

            RenderPass renderPass;
            Result result = vkApi.CreateRenderPass(vkDevice, &renderPassInfo, null, &renderPass);

            if (result != Result.Success)
            {
                throw new InvalidOperationException($"Failed to create Vulkan render pass. Vulkan result: {result}");
            }

            Handle = renderPass;

            logger.Debug("VULKAN:RenderPass", $"VkRenderPass created | Format: {swapchainImageFormat}");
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

            logger.Debug("VULKAN:RenderPass", "Render pass destroyed.");
        }
    }
}
