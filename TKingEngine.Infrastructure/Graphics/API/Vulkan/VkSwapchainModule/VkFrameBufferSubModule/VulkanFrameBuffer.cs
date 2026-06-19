using Silk.NET.Vulkan;

using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule.VkFrameBufferSubModule
{
    /// <summary>
    /// Manages Vulkan framebuffers for each swapchain image.
    /// Each framebuffer binds exactly one <see cref="ImageView"/> to a <see cref="RenderPass"/>.
    /// </summary>
    /// <remarks>
    /// Framebuffers are recreated whenever the swapchain changes.
    /// This class does not manage swapchain lifetime or render pass ownership.
    /// </remarks>
    public sealed unsafe class VulkanFrameBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "FrameBuffer";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk         vkApi;
        // ═══ Logical device for swapchain creation
        private readonly Device     vkDevice;
        // ═══ Render pass the framebuffers are compatible with
        private readonly RenderPass renderPass;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets all Vulkan framebuffers, one per swapchain image.
        /// </summary>
        public Framebuffer[] Framebuffers { get; private set; } = [];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates one Vulkan framebuffer per swapchain image view.
        /// </summary>
        /// <param name="vkApi">Vulkan API entry point.</param>
        /// <param name="vkDevice">Logical Vulkan device.</param>
        /// <param name="renderPass">Compatible render pass.</param>
        /// <param name="imageViews">Swapchain image views.</param>
        /// <param name="extent2D">Swapchain resolution.</param>
        /// <param name="logger">Engine logger.</param>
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

            logger.Debug(
                LogCategory,
                LogContext,
                $"Framebuffers created | Count: {Framebuffers.Length}"
            );
        }

        // ════════════════════════════════════════════════════════════
        // FRAMEBUFFER CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates one framebuffer per swapchain image view.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when framebuffer creation fails.
        /// </exception>
        private void CreateFramebuffers(ImageView[] imageViews, Extent2D extent2D)
        {
            if (imageViews == null || imageViews.Length == 0)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "Framebuffer creation failed: imageViews is null or empty."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} ImageViews array is null or empty."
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
                        PAttachments    = pAttachment + i,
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
                            LogCategory,
                            LogContext,
                            $"vkCreateFramebuffer failed for image view [{i}] with result: {result}"
                        );

                        throw new InvalidOperationException(
                            $"{LogCategory}:{LogContext} VULKAN:Framebuffer — vkCreateFramebuffer failed for image view [{i}]. "
                        );
                    }

                    logger.Trace(
                        LogCategory,
                        LogContext,
                        $"Framebuffer [{i}] created"
                    );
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
                    vkApi.DestroyFramebuffer(
                        vkDevice,
                        Framebuffers[i],
                        null
                    );
                }
            }

            Framebuffers = [];

            isDisposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "Framebuffers destroyed."
            );
        }
    }
}
