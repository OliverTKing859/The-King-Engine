using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkFrameBuffer
{
    /// <summary>
    ///     🖌️ Encapsulates creation, management, and lifetime of Vulkan <b>framebuffers</b>
    ///     bound to the image views of a specific Vulkan swapchain and a compatible render pass.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>VulkanFrameBuffer</b> binds individual <see cref="ImageView"/> attachments to a compatible
    ///         <see cref="RenderPass"/>, enabling the GPU rendering pipeline to output color and depth data.
    ///     </para>
    ///
    ///     <para>
    ///         Execution steps and lifecycle methods:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="CreateFramebuffers"/></term>
    ///                 <description>🖌️ <i>Allocates native Vulkan framebuffers for each swapchain image view.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Destroys all allocated framebuffer handles and releases GPU resources.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <b>Constraints:</b> Framebuffers must be recreated whenever the swapchain extent or render pass configuration changes.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="Vk"/>
    ///         <seealso cref="Device"/>
    ///         <seealso cref="RenderPass"/>
    ///         <seealso cref="ImageView"/>
    ///         <seealso cref="Framebuffer"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanFrameBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "FrameBuffer";

        /// <summary>🛠️ <i>Silk.NET Vulkan API function table reference.</i></summary>
        private readonly Vk         _vkApi;

        /// <summary>🔌 <i>Logical Vulkan device reference.</i></summary>
        private readonly Silk.NET.Vulkan.Device _vkDevice;

        /// <summary>🛣️ <i>Compatible render pass used for framebuffer creation.</i></summary>
        private readonly RenderPass _renderPass;

        /// <summary>🔽 <i>Disposal status guard flag.</i></summary>
        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖌️ Array of created Vulkan framebuffer handles.</summary>
        public Framebuffer[] Framebuffers { get; private set; } = [];

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes the framebuffer manager, allocates all  <see cref="VulkanFrameBuffer"/> immediately
        ///     and exposes the resulting framebuffer collection for rendering.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Validates parameters and immediately initiates the allocation of native Vulkan framebuffer resources.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>Vulkan API function table reference.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical Vulkan device handling resource creation.</i></param>
        /// <param name="renderPass">🛣️ <i>Compatible render pass defining attachment layouts.</i></param>
        /// <param name="imageViews">🔎 <i>Array of image views acting as render target attachments.</i></param>
        /// <param name="extent2D">📋 <i>Two-dimensional dimensions of the target framebuffers.</i></param>
        /// <param name="logger">🖨️ <i>Logger instance for diagnostics and reporting.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when <paramref name="imageViews"/> is null/empty or when Vulkan framebuffer allocation fails.
        /// </exception>
        public VulkanFrameBuffer(
            Vk                     vkApi,
            Silk.NET.Vulkan.Device vkDevice,
            RenderPass             renderPass,
            ImageView[]            imageViews,
            Extent2D               extent2D,
            ILogger                logger
            )
        {
            this._vkApi      = vkApi;
            this._vkDevice   = vkDevice;
            this._renderPass = renderPass;
            this._logger     = logger;

            CreateFramebuffers(imageViews, extent2D);

            logger.Debug(
                LogCategory,
                LogContext,
                $"Framebuffers created | Count: {Framebuffers.Length}"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys all native Vulkan framebuffer handles, clears the managed framebuffer collection and guarantees idempotent disposal.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Safe to invoke multiple times; subsequent calls after the first disposal are ignored.
        ///     </para>
        /// </remarks>
        public void Dispose()
        {
            if (_isDisposed)
                return;

            for (int i = 0; i < Framebuffers.Length; i++)
            {
                if (Framebuffers[i].Handle != 0)
                {
                    _vkApi.DestroyFramebuffer(
                        _vkDevice,
                        Framebuffers[i],
                        null
                        );
                }
            }

            Framebuffers = [];

            _isDisposed = true;

            _logger.Debug(
                LogCategory,
                LogContext,
                "Framebuffers destroyed."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAMEBUFFER CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Allocates Vulkan framebuffer handles for each swapchain image view.
        /// </summary>
        /// <param name="imageViews">🔎 <i>Array of image views acting as attachments.</i></param>
        /// <param name="extent2D">📋 <i>Dimensions for the framebuffers.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when <paramref name="imageViews"/> is null/empty or Vulkan API creation fails.
        /// </exception>
        private void CreateFramebuffers(ImageView[] imageViews, Extent2D extent2D)
        {
            if (imageViews == null || imageViews.Length == 0)
            {
                _logger.Error(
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
                        RenderPass      = _renderPass,
                        AttachmentCount = 1,
                        PAttachments    = pAttachment + i,
                        Width           = extent2D.Width,
                        Height          = extent2D.Height,
                        Layers          = 1
                    };

                    Result result = _vkApi.CreateFramebuffer(
                        _vkDevice,
                        &createInfo,
                        null,
                        out Framebuffers[i]
                        );

                    if (result != Result.Success)
                    {
                        _logger.Error(
                            LogCategory,
                            LogContext,
                            $"vkCreateFramebuffer failed for image view [{i}] with result: {result}"
                            );

                        throw new InvalidOperationException(
                            $"{LogCategory}:{LogContext} VULKAN:Framebuffer — vkCreateFramebuffer failed for image view [{i}]. "
                            );
                    }

                    _logger.Trace(
                        LogCategory,
                        LogContext,
                        $"Framebuffer [{i}] created"
                        );
                }
            }
        }
    }
}
