using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Swapchain.FrameBuffer
{
    /// <summary>
    /// Manages Vulkan framebuffers for each swapchain image.
    /// Each framebuffer binds a single ImageView to a RenderPass.
    /// </summary>
    public sealed unsafe class VulkanFrameBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;
        // ═══ Logical device for swapchain creation
        private readonly Device vkDevice;
        // ═══ Render pass the framebuffers are compatible with
        private readonly RenderPass renderPass;

        // ═══ Engine logger
        private readonly ILogger logger;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// One framebuffer per swapchain image.
        /// </summary>
        public Framebuffer[] Framebuffers { get; private set; } = [];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates one <c>VkFramebuffer</c> per swapchain <see cref="ImageView"/>,
        /// each bound to the supplied <paramref name="renderPass"/> and sized to
        /// <paramref name="extent2D"/>.
        /// </summary>
        /// <param name="vkApi">The Silk.NET Vulkan API entry point.</param>
        /// <param name="vkDevice">The logical device used for framebuffer creation.</param>
        /// <param name="renderPass">The render pass the framebuffers must be compatible with.</param>
        /// <param name="imageViews">One image view per swapchain image.</param>
        /// <param name="extent2D">The swapchain resolution (width × height).</param>
        /// <param name="logger">The engine logger used for diagnostics.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when Vulkan reports a failure during framebuffer creation.
        /// </exception>
        public VulkanFrameBuffer(
            Vk          vkApi,
            Device      vkDevice,
            RenderPass  renderPass,
            ImageView[] imageViews,
            Extent2D    extent2D,
            ILogger     logger
            )
        {
            this.vkApi      = vkApi;
            this.vkDevice   = vkDevice;
            this.renderPass = renderPass;
            this.logger     = logger;

            CreateFramebuffers(imageViews, extent2D);

            logger.Info("VULKAN:Framebuffer",
                "Vulkan Framebuffers created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // FRAMEBUFFER CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates one framebuffer per swapchain image view.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when Vulkan fails to create a framebuffer.
        /// </exception>
        private void CreateFramebuffers(ImageView[] imageViews, Extent2D extent2D)
        {
            if (imageViews == null || imageViews.Length == 0)
            {
                logger.Error("VULKAN:Framebuffer",
                    "No image views provided for framebuffer creation."
                );

                throw new InvalidOperationException(
                    "ImageViews array is null or empty."
                );
            }

            Framebuffers = new Framebuffer[imageViews.Length];

            fixed (ImageView* pAttachment = imageViews)
            {
                for (int i = 0; i < imageViews.Length; i++)
                {
                    // ═══ Pin the current ImageView so its address is stable during the Vulkan call
                    FramebufferCreateInfo createInfo = new()
                    {
                        SType           = StructureType.FramebufferCreateInfo,
                        RenderPass      = renderPass,
                        AttachmentCount = 1,
                        PAttachments    = &pAttachment[i],
                        Width           = extent2D.Width,
                        Height          = extent2D.Height,
                        Layers          = 1
                    };

                    Result result = vkApi.CreateFramebuffer(
                        vkDevice,
                        &createInfo,
                        null,
                        out Framebuffers[i]
                        );

                    if (result != Result.Success)
                    {
                        logger.Error(
                            "VULKAN:Framebuffer",
                            $"vkCreateFramebuffer failed for image view [{i}] with result: {result}"
                        );

                        throw new InvalidOperationException(
                            $"VULKAN:Framebuffer — vkCreateFramebuffer failed for image view [{i}]. "
                        );
                    }
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed)
                return;

            for (int i = 0; i < Framebuffers.Length; i++)
            {
                if (Framebuffers[i].Handle != 0)
                {
                    vkApi.DestroyFramebuffer(vkDevice, Framebuffers[i], null);
                }
            }

            Framebuffers = [];

            isDisposed = true;

            logger.Debug("VULKAN:Framebuffer", "Framebuffers destroyed.");
        }
    }
}
