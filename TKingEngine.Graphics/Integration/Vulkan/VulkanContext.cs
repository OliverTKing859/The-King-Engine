using System.Collections.Generic;
using System.Linq;
using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;
using TKingEngine.Graphics.Pipeline;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Graphics.Integration.Vulkan.Settings;
using TKingEngine.Graphics.Integration.Vulkan.VKShader;
using TKingEngine.Graphics.Integration.Vulkan.VkDevice.VkDeviceContext;
using TKingEngine.Graphics.Integration.Vulkan.VkDevice.VkPhysicalDevice;
using TKingEngine.Graphics.Integration.Vulkan.VkPipeline.VkGraphicsPipeline;
using TKingEngine.Graphics.Integration.Vulkan.VkRender.VkRenderer;
using TKingEngine.Graphics.Integration.Vulkan.VkResource.VkDescriptor;
using TKingEngine.Graphics.Commands.Submission;

namespace TKingEngine.Graphics.Integration.Vulkan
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
        private readonly Dictionary<PipelineKey, VulkanGraphicsPipeline> vkGraphicsPipelines;
        private RenderPass pipelineRenderPass;
        private bool       hasPipelineRenderPass;
        private VulkanShaderBinary           vkVertexShader;
        private VulkanShaderBinary           vkFragmentShader;
        private CompiledShaderArtifact       vkVertexShaderArtifact;
        private CompiledShaderArtifact       vkFragmentShaderArtifact;
        private VulkanDescriptorManager?             descriptorManager;
        private readonly Func<string, ShaderStage, CompiledShaderArtifact> shaderResolver;
        // Thread-safe queue of vertex-shader logical paths whose dependent pipelines
        // need to be invalidated on the next render frame.
        private readonly System.Collections.Concurrent.ConcurrentQueue<string> pendingPipelineInvalidations = new();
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
            , Func<string, ShaderStage, CompiledShaderArtifact> shaderResolver
            )
        {
            this.logger = logger;
            this.shaderResolver = shaderResolver ?? throw new ArgumentNullException(nameof(shaderResolver));
            vkVertexShaderArtifact = vertShader ?? throw new ArgumentNullException(nameof(vertShader));
            vkFragmentShaderArtifact = fragShader ?? throw new ArgumentNullException(nameof(fragShader));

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

            if (presenter.SwapchainManager.Swapchain?.RenderPass?.Handle == null)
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

            vkVertexShader = new VulkanShaderBinary(vkContext.Api, device.NativeDevice.LogicalDevice, vkVertexShaderArtifact, logger);
            vkFragmentShader = new VulkanShaderBinary(vkContext.Api, device.NativeDevice.LogicalDevice, vkFragmentShaderArtifact, logger);
            descriptorManager = new VulkanDescriptorManager(vkContext.Api, device.NativeDevice.LogicalDevice);

            vkGraphicsPipelines = new Dictionary<PipelineKey, VulkanGraphicsPipeline>();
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
                (layout, renderPass, pipeline) => GetOrCreatePipeline(layout, renderPass, pipeline),
                descriptorManager,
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
            // Apply any pending hot-reload shader/pipeline invalidations before the frame starts.
            DrainPendingPipelineInvalidations();
            vkRenderer.Execute(submission);
        }

        public void BindFrameCompletionHandler(Action<ulong> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            vkRenderer.BindFrameCompletionHandler(handler);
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
            device.WaitIdle();
            foreach (VulkanGraphicsPipeline pipeline in vkGraphicsPipelines.Values)
                pipeline.Dispose();
            vkGraphicsPipelines.Clear();
            presenter.Resize(extent);
        }

        public void ReleaseDescriptorResources()
        {
            if (descriptorManager is null)
                return;

            device.WaitIdle();
            descriptorManager.Dispose();
            descriptorManager = null;
        }

        private VulkanGraphicsPipeline GetOrCreatePipeline(
            GraphicsVertexLayout layout,
            RenderPass           renderPass,
            GraphicsPipelineDescription pipelineDescription)
        {
            ArgumentNullException.ThrowIfNull(pipelineDescription);

            string shaderPath;
            bool isOverlayPipeline;
            switch (pipelineDescription)
            {
                case GraphicsOverlayPipelineDescription overlayDesc:
                    shaderPath = overlayDesc.ShaderPath;
                    isOverlayPipeline = true;
                    break;
                case GraphicsShaderPipelineDescription shaderDesc:
                    shaderPath = shaderDesc.ShaderPath;
                    isOverlayPipeline = false;
                    break;
                default:
                    throw new InvalidOperationException(
                        $"The Vulkan backend does not support pipeline descriptions of type '{pipelineDescription.GetType().Name}'.");
            }
            if (string.IsNullOrWhiteSpace(shaderPath))
                throw new InvalidOperationException("A shader path is required for a graphics pipeline.");

            if (!hasPipelineRenderPass || pipelineRenderPass.Handle != renderPass.Handle)
            {
                foreach (VulkanGraphicsPipeline cachedPipeline in vkGraphicsPipelines.Values)
                    cachedPipeline.Dispose();
                vkGraphicsPipelines.Clear();
                pipelineRenderPass = renderPass;
                hasPipelineRenderPass = true;
            }

            PipelineKey key = new(layout, pipelineDescription);
            if (vkGraphicsPipelines.TryGetValue(key, out VulkanGraphicsPipeline? pipeline))
                return pipeline;

            VulkanDescriptorManager descriptors = descriptorManager
                ?? throw new InvalidOperationException("Descriptor resources have already been released.");

            CompiledShaderArtifact vertexShader = shaderPath.Equals(
                vkVertexShaderArtifact.Name, StringComparison.OrdinalIgnoreCase)
                ? vkVertexShaderArtifact
                : shaderResolver(shaderPath, ShaderStage.Vertex);
            string fragmentPath = shaderPath.EndsWith(".vert", StringComparison.OrdinalIgnoreCase)
                ? $"{shaderPath[..^5]}.frag"
                : shaderPath;
            CompiledShaderArtifact fragmentShader = shaderResolver(fragmentPath, ShaderStage.Fragment);

            VulkanShaderBinary? ownedVertexBinary = null;
            VulkanShaderBinary? ownedFragmentBinary = null;
            try
            {
                VulkanShaderBinary vertexBinary = vertexShader.Name == vkVertexShaderArtifact.Name
                    ? vkVertexShader
                    : ownedVertexBinary = new VulkanShaderBinary(
                        vkContext.Api,
                        device.NativeDevice.LogicalDevice,
                        vertexShader,
                        logger);
                VulkanShaderBinary fragmentBinary = fragmentShader.Name == vkFragmentShaderArtifact.Name
                    ? vkFragmentShader
                    : ownedFragmentBinary = new VulkanShaderBinary(
                        vkContext.Api,
                        device.NativeDevice.LogicalDevice,
                        fragmentShader,
                        logger);

                pipeline = new VulkanGraphicsPipeline(
                    vkContext.Api,
                    device.NativeDevice.LogicalDevice,
                    renderPass,
                    vertexBinary.Handle,
                    fragmentBinary.Handle,
                    layout,
                    descriptors.Layout,
                    logger,
                    isOverlayPipeline);
                vkGraphicsPipelines.Add(key, pipeline);
                return pipeline;
            }
            finally
            {
                ownedFragmentBinary?.Dispose();
                ownedVertexBinary?.Dispose();
            }
        }

        /// <summary>
        ///     Enqueues a request to invalidate all cached pipelines that reference
        ///     <paramref name="vertexShaderLogicalPath"/>. Safe to call from any thread.
        ///     The actual disposal runs on the render thread at the start of the next frame.
        /// </summary>
        public void RequestPipelineInvalidation(string vertexShaderLogicalPath)
        {
            if (!string.IsNullOrWhiteSpace(vertexShaderLogicalPath))
                pendingPipelineInvalidations.Enqueue(vertexShaderLogicalPath);
        }

        private void DrainPendingPipelineInvalidations()
        {
            if (pendingPipelineInvalidations.IsEmpty)
                return;

            // GPU stall: safe because hot reload is infrequent and DeviceWaitIdle is
            // the same synchronization used during swapchain recreation.
            device.WaitIdle();

            while (pendingPipelineInvalidations.TryDequeue(out string? path))
                ApplyPipelineInvalidation(path);
        }

        private void ApplyPipelineInvalidation(string vertexShaderPath)
        {
            // Dispose and remove all cached pipelines that use the given vertex shader.
            List<PipelineKey> affected = vkGraphicsPipelines.Keys
                .Where(k => PipelineUsesShader(k.Pipeline, vertexShaderPath))
                .ToList();

            foreach (PipelineKey key in affected)
            {
                if (vkGraphicsPipelines.Remove(key, out VulkanGraphicsPipeline? old))
                    old.Dispose();
            }

            logger.Info(LogCategory, LogContext,
                $"Pipeline invalidation applied for shader '{vertexShaderPath}' "
                + $"({affected.Count} pipeline(s) disposed).");

            // Derive the paired fragment path for the invalidated vertex shader.
            string fragmentPath = vertexShaderPath.EndsWith(".vert", StringComparison.OrdinalIgnoreCase)
                ? $"{vertexShaderPath[..^5]}.frag"
                : vertexShaderPath;

            // If the bootstrap vertex shader was reloaded, recreate its VkShaderModule so
            // future pipeline creation reuses the new bytecode instead of the stale module.
            if (string.Equals(vkVertexShaderArtifact.Name, vertexShaderPath, StringComparison.OrdinalIgnoreCase))
            {
                vkVertexShader.Dispose();
                vkVertexShaderArtifact = shaderResolver(vertexShaderPath, ShaderStage.Vertex);
                vkVertexShader = new VulkanShaderBinary(
                    vkContext.Api, device.NativeDevice.LogicalDevice, vkVertexShaderArtifact, logger);
                logger.Info(LogCategory, LogContext,
                    $"Bootstrap vertex shader module updated: '{vertexShaderPath}'.");
            }

            // Similarly for the bootstrap fragment shader.
            if (string.Equals(vkFragmentShaderArtifact.Name, fragmentPath, StringComparison.OrdinalIgnoreCase))
            {
                vkFragmentShader.Dispose();
                vkFragmentShaderArtifact = shaderResolver(fragmentPath, ShaderStage.Fragment);
                vkFragmentShader = new VulkanShaderBinary(
                    vkContext.Api, device.NativeDevice.LogicalDevice, vkFragmentShaderArtifact, logger);
                logger.Info(LogCategory, LogContext,
                    $"Bootstrap fragment shader module updated: '{fragmentPath}'.");
            }
        }

        private static bool PipelineUsesShader(GraphicsPipelineDescription desc, string vertexShaderPath)
        {
            string? pipelinePath = desc switch
            {
                GraphicsShaderPipelineDescription  sd => sd.ShaderPath,
                GraphicsOverlayPipelineDescription od => od.ShaderPath,
                _ => null
            };
            return string.Equals(pipelinePath, vertexShaderPath, StringComparison.OrdinalIgnoreCase);
        }

        private readonly record struct PipelineKey(GraphicsVertexLayout Layout, GraphicsPipelineDescription Pipeline);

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
            descriptorManager?.Dispose();
            descriptorManager = null;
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
