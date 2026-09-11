using Silk.NET.Vulkan;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Graphics.API.SilkNet.Vulkan.Settings;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkDevice.VkDeviceContext;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkDevice.VkPhysicalDevice;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkPipeline.VkGraphicsPipeline;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkRender.VkRenderer;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VKShader;
using TKingEngine.Graphics.Commands;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;
using TKingEngine.Graphics.Pipeline;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkVertex;
using TKingEngine.API.Module.Mesh;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Graphics.Config;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan
{
    /// <summary>
    ///     Vulkan runtime composition root coordinating device, command and presentation execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧠 Instantiates and connects all individual Vulkan subsystems in strict construction order,
    ///         exposing a minimal API for <see cref="VulkanBackend"/> without containing raw Vulkan logic.
    ///     </para>
    ///     <para>
    ///         Subsystems are constructed in sequential order:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="VulkanDeviceContext"/></term>
    ///                 <description>🌋 <i>VkInstance and DebugMessenger setup.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanSurface"/></term>
    ///                 <description>🪞 <i>OS window surface connection (VkSurfaceKHR).</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanPhysicalLogicalDevice"/></term>
    ///                 <description>📼 <i>Physical and logical device selection and queues.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanSwapchainManager"/></term>
    ///                 <description>⛓️ <i>Swapchain initialization and recreation handler.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandPool"/></term>
    ///                 <description>💾 <i>Command memory allocator for graphics queue.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandBuffer"/></term>
    ///                 <description>📦 <i>Primary buffer allocation for frame rendering commands.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandRecorder"/></term>
    ///                 <description>📹 <i>GPU command recorder utility.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanSynchronization"/></term>
    ///                 <description>🔄️ <i>Frame synchronization primitives (Fences, Semaphores).</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Swapchain RenderPass</term>
    ///                 <description>🛣️ <i>Initial render pass configuration from swapchain.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanGraphicsPipeline"/></term>
    ///                 <description>🐍 <i>Graphics pipeline and shader state binding.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="KhrSwapchain"/></term>
    ///                 <description>🗃️ <i>KHR swapchain device extension binding.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanRenderer"/></term>
    ///                 <description>🪄 <i>Per-frame orchestration renderer.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ Disposal MUST be executed in exact reverse construction order to ensure safe resource teardown.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanBackend"/>
    ///         <seealso cref="VulkanRenderer"/>
    ///         <seealso cref="VulkanSwapchainManager"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanContext : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category for Vulkan context.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging Context identifier.</i></summary>
        private static readonly string      LogContext  = nameof(VulkanContext);

        /// <summary>🌋 <i>Vulkan API instance and validation layer context.</i></summary>
        private readonly VulkanDeviceContext vkContext;
        /// <summary>🔌 <i>Concrete Vulkan graphics device for the current runtime path.</i></summary>
        private readonly VulkanGraphicsDevice device;
        /// <summary>🪟 <i>Concrete Vulkan presenter for the current runtime path.</i></summary>
        private readonly VulkanPresenter     presenter;
        /// <summary>🐍 <i>Graphics pipeline layout and shader configuration.</i></summary>
        private readonly Dictionary<GraphicsVertexLayout, VulkanGraphicsPipeline> vkGraphicsPipelines;
        private readonly VulkanShaderBinary           vkVertexShader;
        private readonly VulkanShaderBinary           vkFragmentShader;
        /// <summary>🪄 <i>Per-frame rendering execution pipeline.</i></summary>
        private readonly VulkanRenderer               vkRenderer;
        /// <summary>🔽 <i>Disposal guard status flag.</i></summary>
        private bool isDisposed;

        public VulkanGraphicsDevice Device => device;

        public VulkanPresenter Presenter => presenter;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Constructs the complete Vulkan runtime graph by creating,
        ///     connecting, and initializing all required Vulkan subsystems.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Performs deterministic sequence initialization of device, surface, swapchain, pipeline,
        ///         and synchronization objects.
        ///     </para>
        ///     <para>
        ///         ⚠️ This constructor allocates underlying GPU resources and MUST be called only once per backend lifetime.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🖨️ <i>Logging instance used for Vulkan diagnostic outputs.</i></param>
        /// <param name="surface">🪟 <i>Native target and initial extent for surface creation.</i></param>
        /// <param name="graphicsConfig">⚙️ <i>Backend-independent presentation configuration.</i></param>
        /// <param name="settings">📦 <i>Vulkan API and validation configuration.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when initial render pass creation fails or when required device extensions are unavailable.
        /// </exception>
        public VulkanContext(
            ILogger              logger,
            PresentationDescription  surface,
            GraphicsConfig       graphicsConfig,
            VulkanSettings       settings,
            CompiledShaderArtifact vertShader,
            CompiledShaderArtifact fragShader
            )
        {
            this.logger = logger;

            vkContext = new VulkanDeviceContext(settings, logger);

            var surfaceResource = new VulkanSurfaceResource(
                vkContext.Api,
                vkContext.Instance.Handle,
                surface,
                logger);

            var deviceWrapper = new VulkanPhysicalLogicalDevice(
                vkContext.Api,
                vkContext.Instance.Handle,
                surfaceResource.NativeSurface.Handle,
                logger
            );

            device = new VulkanGraphicsDevice(vkContext.Api, deviceWrapper, logger);
            presenter = new VulkanPresenter(
                vkContext.Api,
                vkContext.Instance.Handle,
                device,
                surfaceResource,
                graphicsConfig,
                logger);

            presenter.SwapchainManager.EnsureSwapchain();

            RenderPass initialRenderPass;

            if (presenter.SwapchainManager.Swapchain?.RenderPass?.Handle != null)
                initialRenderPass = presenter.SwapchainManager.Swapchain.RenderPass.Handle;

            else
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "Initial swapchain build succeeded " +
                    "but RenderPass handle is null. Engine state is inconsistent."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Initial swapchain build succeeded " +
                    "but RenderPass handle is null. Engine state is inconsistent."
                );
            }

            vkVertexShader = new VulkanShaderBinary(vkContext.Api, device.NativeDevice.LogicalDevice, vertShader, logger);
            vkFragmentShader = new VulkanShaderBinary(vkContext.Api, device.NativeDevice.LogicalDevice, fragShader, logger);

            vkGraphicsPipelines = new Dictionary<GraphicsVertexLayout, VulkanGraphicsPipeline>();
            GraphicsVertexLayout defaultLayout = new(
                [
                    new MeshVertexElement("POSITION", 2, MeshVertexElementFormat.Float32, 0, 0),
                    new MeshVertexElement("COLOR", 3, MeshVertexElementFormat.Float32, 8, 1)
                ],
                20);
            GetOrCreatePipeline(defaultLayout, initialRenderPass);

            vkRenderer = new VulkanRenderer(
                vkContext.Api,
                device.NativeDevice.LogicalDevice,
                presenter.GraphicsQueue,
                presenter.PresentQueue,
                presenter.SwapchainManager.KhrSwapchain,
                presenter.SwapchainManager,
                device.CommandBuffer,
                device.CommandRecorder,
                presenter.Synchronization,
                layout => GetOrCreatePipeline(layout, initialRenderPass),
                logger
            );

            presenter.AttachSubmissionHandler(Execute);

            logger.Info(
                LogCategory,
                LogContext,
                "VulkanCoreContext ready."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC API  —  consumed by VulkanBackend only
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄️ Executes one complete frame rendering cycle (Acquire → Record → Submit → Present).
        /// </summary>
        /// <remarks>
        ///     Delegates render loop execution to internal <see cref="VulkanRenderer"/> while utilizing frame timing metadata.
        /// </remarks>
        /// <param name="frameContext">⌛ <i>Context providing current frame timing and frame ID metadata.</i></param>
        public void Execute(GraphicsSubmission submission)
        {
            ArgumentNullException.ThrowIfNull(submission);
            vkRenderer.Execute(submission);
        }

        /// <summary>
        ///     ⛓️ Flags the current swapchain state as dirty for recreation on the next frame boundary.
        /// </summary>
        /// <remarks>
        ///     Actual GPU surface recreation is deferred until safe execution via <see cref="VulkanSwapchainManager.EnsureSwapchain"/>.
        /// </remarks>
        /// <param name="extent">📋 <i>Target frame dimensions in pixels.</i></param>
        public void RecreateSwapchain(GraphicsExtent2D extent)
        {
            presenter.Resize(extent);
        }

        private VulkanGraphicsPipeline GetOrCreatePipeline(GraphicsVertexLayout layout, RenderPass renderPass)
        {
            if (vkGraphicsPipelines.TryGetValue(layout, out VulkanGraphicsPipeline? pipeline))
                return pipeline;

            pipeline = new VulkanGraphicsPipeline(
                vkContext.Api,
                device.NativeDevice.LogicalDevice,
                renderPass,
                vkVertexShader.Handle,
                vkFragmentShader.Handle,
                layout,
                logger);
            vkGraphicsPipelines.Add(layout, pipeline);
            return pipeline;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Waits for GPU idle and releases all allocated Vulkan resources in reverse construction order.
        /// </summary>
        /// <remarks>
        ///     Blocks CPU execution via <c>vkDeviceWaitIdle</c> before destroying handles to prevent execution errors.
        /// </remarks>
        public void Dispose()
        {
            if (isDisposed) return;
            isDisposed = true;

            logger.Info(
                LogCategory,
                LogContext,
                "Disposing VulkanCoreContext..."
            );

            // Block the CPU until all GPU work is complete before releasing resources.
            device.WaitIdle();

            // Dispose in strict reverse construction order.
            // Disposes owned Vulkan resources.
            foreach (VulkanGraphicsPipeline pipeline in vkGraphicsPipelines.Values)
                pipeline.Dispose();
            vkGraphicsPipelines.Clear();
            vkVertexShader.Dispose();
            vkFragmentShader.Dispose();
            presenter.Dispose();
            device.Dispose();
            vkContext.Dispose();

            logger.Info(
                LogCategory,
                LogContext,
                "VulkanCoreContext disposed."
            );
        }
    }
}
