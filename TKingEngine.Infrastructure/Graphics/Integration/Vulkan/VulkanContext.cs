using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.Settings;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKShader;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkDevice.VkDeviceContext;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkDevice.VkPhysicalDevice;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline.VkGraphicsPipeline;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkRender.VkRenderer;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkDescriptor;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkSynchronization;

using TKingEngine.Neutral.Graphics.Commands.Submission;
using TKingEngine.Neutral.Graphics.Pipeline;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;
using TKingEngine.Neutral.Graphics.Shader;
using TKingEngine.Neutral.Graphics.Shader.Pipeline;
using TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan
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
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging Category for Vulkan context.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context identifier.</i></summary>
        private static readonly string      LogContext  = nameof(VulkanContext);

        /// <summary>🌋 <i>Vulkan API instance and validation layer context.</i></summary>
        private readonly VulkanDeviceContext _vkContext;

        /// <summary>🔌 <i>Concrete Vulkan graphics device for the current runtime path.</i></summary>
        private readonly VulkanGraphicsDevice _device;

        /// <summary>🪟 <i>Concrete Vulkan presenter for the current runtime path.</i></summary>
        private readonly VulkanPresenter     _presenter;

        /// <summary>🐍 <i>Graphics pipeline layout and shader configuration.</i></summary>
        private readonly Dictionary<PipelineKey, VulkanGraphicsPipeline>   _vkGraphicsPipelines;
        private readonly Dictionary<PipelineKey, VulkanGraphicsPipeline>   _fallbackGraphicsPipelines = new();
        private readonly Dictionary<string, VulkanPipelineLayout>          _contractLayouts = new(StringComparer.Ordinal);
        private readonly List<RetiredPipeline>                             _retiredPipelines = new();
        private readonly List<RetiredLayout>                               _retiredLayouts = new();
        private          RenderPass                                        _pipelineRenderPass;
        private          bool                                              _hasPipelineRenderPass;
        private          VulkanShaderBinary                                _vkVertexShader;
        private          VulkanShaderBinary                                _vkFragmentShader;
        private          CompiledShaderArtifact                            _vkVertexShaderArtifact;
        private          CompiledShaderArtifact                            _vkFragmentShaderArtifact;
        private          VulkanDescriptorManager?                          _descriptorManager;
        private readonly Func<string, ShaderStage, CompiledShaderArtifact> _shaderResolver;
        private readonly Func<ShaderArtifactId, CompiledShaderArtifact>    _artifactResolver;
        // Thread-safe queue of vertex-shader logical paths whose dependent pipelines
        // need to be invalidated on the next render frame.
        private readonly System.Collections.Concurrent.ConcurrentQueue<string> _pendingPipelineInvalidations = new();

        /// <summary>🪄 <i>Per-frame rendering execution pipeline.</i></summary>
        private readonly VulkanRenderer               _vkRenderer;

        /// <summary>🔽 <i>Disposal guard status flag.</i></summary>
        private bool _isDisposed;

        public VulkanGraphicsDevice Device => _device;

        public VulkanPresenter Presenter => _presenter;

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
            ILogger                                              logger,
            PresentationDescription                              surface,
            GraphicsConfig                                       graphicsConfig,
            VulkanSettings                                       settings,
            CompiledShaderArtifact                               vertShader,
            CompiledShaderArtifact                               fragShader
             , Func<string, ShaderStage, CompiledShaderArtifact> shaderResolver,
             Func<ShaderArtifactId, CompiledShaderArtifact>      artifactResolver
            )
        {
            this._logger              = logger;
            this._shaderResolver      = shaderResolver   ?? throw new ArgumentNullException(nameof(shaderResolver));
            this._artifactResolver    = artifactResolver ?? throw new ArgumentNullException(nameof(artifactResolver));
            _vkVertexShaderArtifact   = vertShader       ?? throw new ArgumentNullException(nameof(vertShader));
            _vkFragmentShaderArtifact = fragShader       ?? throw new ArgumentNullException(nameof(fragShader));

            _vkContext = new VulkanDeviceContext(settings, logger);

            var surfaceResource = new VulkanSurfaceResource(
                _vkContext.Api,
                _vkContext.Instance.Handle,
                surface,
                logger
                );

            var deviceWrapper = new VulkanPhysicalLogicalDevice(
                _vkContext.Api,
                _vkContext.Instance.Handle,
                surfaceResource.NativeSurface.Handle,
                logger
                );

            _device    = new VulkanGraphicsDevice(
                _vkContext.Api,
                deviceWrapper,
                logger
                );
            _presenter = new VulkanPresenter(
                _vkContext.Api,
                _vkContext.Instance.Handle,
                _device,
                surfaceResource,
                graphicsConfig,
                logger
                );

            _presenter.SwapchainManager.EnsureSwapchain();

            if (_presenter.SwapchainManager.Swapchain?.RenderPass?.Handle == null)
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

            _vkVertexShader    = new VulkanShaderBinary(
                _vkContext.Api,
                _device.NativeDevice.LogicalDevice,
                _vkVertexShaderArtifact,
                logger
                );
            _vkFragmentShader  = new VulkanShaderBinary(
                _vkContext.Api,
                _device.NativeDevice.LogicalDevice,
                _vkFragmentShaderArtifact,
                logger
                );
            _descriptorManager = new VulkanDescriptorManager(_vkContext.Api, _device.NativeDevice.LogicalDevice);

            _vkGraphicsPipelines = new Dictionary<PipelineKey, VulkanGraphicsPipeline>();
            _vkRenderer          = new VulkanRenderer(
                _vkContext.Api,
                _device.NativeDevice.LogicalDevice,
                _presenter.GraphicsQueue,
                _presenter.PresentQueue,
                _presenter.SwapchainManager.KhrSwapchain,
                _presenter.SwapchainManager,
                _device.CommandBuffer,
                _device.CommandRecorder,
                _presenter.Synchronization,
                 (layout, renderPass, pipeline, polygonMode, topology) => GetOrCreatePipeline(
                     layout,
                     renderPass,
                     pipeline,
                     polygonMode,
                     topology
                     ),
                _descriptorManager,
                logger
                );

            _presenter.AttachSubmissionHandler(Execute);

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
            _vkRenderer.Execute(submission);
        }

        public void BindFrameCompletionHandler(Action<ulong> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            _vkRenderer.BindFrameCompletionHandler(frameId =>
            {
                RetireCompletedResources();
                handler(frameId);
            }
            );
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
            _device.WaitIdle();
            foreach (VulkanGraphicsPipeline pipeline in _vkGraphicsPipelines.Values)
                pipeline.Dispose();
            _vkGraphicsPipelines.Clear();
            foreach (VulkanGraphicsPipeline pipeline in _fallbackGraphicsPipelines.Values)
                pipeline.Dispose();
            _fallbackGraphicsPipelines.Clear();
            foreach (RetiredPipeline pipeline in _retiredPipelines)
                pipeline.Pipeline.Dispose();
            _retiredPipelines.Clear();
            foreach (VulkanPipelineLayout layout in _contractLayouts.Values)
                layout.Dispose();
            _contractLayouts.Clear();
            foreach (RetiredLayout layout in _retiredLayouts)
                layout.Layout.Dispose();
            _retiredLayouts.Clear();
            _presenter.Resize(extent);
        }

        public void ReleaseDescriptorResources()
        {
            if (_descriptorManager is null)
                return;

            _device.WaitIdle();
            _vkRenderer.DetachDescriptorManager(_descriptorManager);
            _descriptorManager.Dispose();
            _descriptorManager = null;
        }

        /// <summary>
        ///     Enqueues a request to invalidate all cached pipelines that reference
        ///     <paramref name="vertexShaderLogicalPath"/>. Safe to call from any thread.
        ///     The actual disposal runs on the render thread at the start of the next frame.
        /// </summary>
        public void RequestPipelineInvalidation(string vertexShaderLogicalPath)
        {
            if (!string.IsNullOrWhiteSpace(vertexShaderLogicalPath))
                _pendingPipelineInvalidations.Enqueue(vertexShaderLogicalPath);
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
            if (_isDisposed)
                return;

            _isDisposed = true;

            _logger.Info(
                LogCategory,
                LogContext,
                "Disposing VulkanCoreContext..."
                );

            // Block the CPU until all GPU work is complete before releasing resources.
            _device.WaitIdle();

            // Dispose in strict reverse construction order.
            // Disposes owned Vulkan resources.
            foreach (VulkanGraphicsPipeline pipeline in _vkGraphicsPipelines.Values)
                pipeline.Dispose();
            _vkGraphicsPipelines.Clear();
            foreach (VulkanGraphicsPipeline pipeline in _fallbackGraphicsPipelines.Values)
                pipeline.Dispose();
            _fallbackGraphicsPipelines.Clear();
            foreach (VulkanPipelineLayout layout in _contractLayouts.Values)
                layout.Dispose();
            _contractLayouts.Clear();
            if (_descriptorManager is { } descriptorManager)
            {
                _vkRenderer.DetachDescriptorManager(descriptorManager);
                descriptorManager.Dispose();
            }
            _descriptorManager = null;
            _vkVertexShader.Dispose();
            _vkFragmentShader.Dispose();
            _presenter.Dispose();
            _device.Dispose();
            _vkContext.Dispose();

            _logger.Info(
                LogCategory,
                LogContext,
                "VulkanCoreContext disposed."
                );
        }

        private VulkanGraphicsPipeline GetOrCreatePipeline(
            GraphicsVertexLayout        layout,
            RenderPass                  renderPass,
            GraphicsPipelineDescription pipelineDescription,
            GraphicsPolygonMode         polygonMode = GraphicsPolygonMode.Fill,
            GraphicsPrimitiveTopology   topology = GraphicsPrimitiveTopology.TriangleList
            )
        {
            ArgumentNullException.ThrowIfNull(pipelineDescription);

            if (pipelineDescription is GraphicsPipelineContractDescription contract)
                return GetOrCreateContractPipeline(
                    layout,
                    renderPass,
                    contract,
                    polygonMode,
                    topology
                    );

            string shaderPath;
            bool isBlendedPipeline;
            switch (pipelineDescription)
            {
                case GraphicsBlendedPipelineDescription blendedDesc:
                    shaderPath = blendedDesc.ShaderPath;
                    isBlendedPipeline = true;
                    break;
                case GraphicsShaderPipelineDescription shaderDesc:
                    shaderPath = shaderDesc.ShaderPath;
                    isBlendedPipeline = false;
                    break;
                default:
                    throw new InvalidOperationException(
                        $"The Vulkan backend does not support pipeline descriptions of type '{pipelineDescription.GetType().Name}'."
                        );
            }
            if (string.IsNullOrWhiteSpace(shaderPath))
                throw new InvalidOperationException(
                    "A shader path is required for a graphics pipeline."
                    );

            bool isDebugPipeline = shaderPath.StartsWith(
                "engine://shaders/debug/", StringComparison.OrdinalIgnoreCase
                )
                || shaderPath.StartsWith(
                "engine://shaders/ddebug/", StringComparison.OrdinalIgnoreCase
                );
            bool isUntexturedPipeline = shaderPath.StartsWith(
                "engine://shaders/untextured/", StringComparison.OrdinalIgnoreCase
                );

            if (!_hasPipelineRenderPass || _pipelineRenderPass.Handle != renderPass.Handle)
            {
                foreach (VulkanGraphicsPipeline cachedPipeline in _vkGraphicsPipelines.Values)
                    RetirePipeline(cachedPipeline);
                _vkGraphicsPipelines.Clear();
                foreach (VulkanGraphicsPipeline cachedPipeline in _fallbackGraphicsPipelines.Values)
                    RetirePipeline(cachedPipeline);
                _fallbackGraphicsPipelines.Clear();
                foreach (VulkanPipelineLayout cachedLayout in _contractLayouts.Values)
                    RetireLayout(cachedLayout);
                _contractLayouts.Clear();
                _pipelineRenderPass = renderPass;
                _hasPipelineRenderPass = true;
            }

            PipelineKey key = new(layout, pipelineDescription, polygonMode, topology);
            if (_vkGraphicsPipelines.TryGetValue(key, out VulkanGraphicsPipeline? pipeline))
                return pipeline;

            VulkanDescriptorManager descriptors = _descriptorManager
                ?? throw new InvalidOperationException(
                    "Descriptor resources have already been released."
                    );

            CompiledShaderArtifact vertexShader = shaderPath.Equals(
                 _vkVertexShaderArtifact.Name, StringComparison.OrdinalIgnoreCase
                 )
                ? _vkVertexShaderArtifact
                : _shaderResolver(shaderPath, ShaderStage.Vertex);
            string fragmentPath = shaderPath.EndsWith(".vert", StringComparison.OrdinalIgnoreCase)
                ? $"{shaderPath[..^5]}.frag"
                : shaderPath;
            CompiledShaderArtifact fragmentShader = _shaderResolver(fragmentPath, ShaderStage.Fragment);

            VulkanShaderBinary? ownedVertexBinary = null;
            VulkanShaderBinary? ownedFragmentBinary = null;
            try
            {
                VulkanShaderBinary vertexBinary = vertexShader.Id == _vkVertexShaderArtifact.Id
                    ? _vkVertexShader
                    : ownedVertexBinary = new VulkanShaderBinary(
                        _vkContext.Api,
                        _device.NativeDevice.LogicalDevice,
                        vertexShader,
                        _logger
                        );
                VulkanShaderBinary fragmentBinary = fragmentShader.Id == _vkFragmentShaderArtifact.Id
                    ? _vkFragmentShader
                    : ownedFragmentBinary = new VulkanShaderBinary(
                        _vkContext.Api,
                        _device.NativeDevice.LogicalDevice,
                        fragmentShader,
                        _logger
                        );

                pipeline = new VulkanGraphicsPipeline(
                    _vkContext.Api,
                    _device.NativeDevice.LogicalDevice,
                    renderPass,
                    vertexBinary.Handle,
                    fragmentBinary.Handle,
                    layout,
                    descriptors.Layout,
                    _logger,
                    isBlendedPipeline,
                    vertexShader.EntryPoint,
                    fragmentShader.EntryPoint,
                    polygonMode,
                    cullBack: !isDebugPipeline,
                    alphaBlend: isUntexturedPipeline,
                    topology: topology
                    );
                if (_fallbackGraphicsPipelines.Remove(key, out VulkanGraphicsPipeline? previous))
                    RetirePipeline(previous);
                _vkGraphicsPipelines.Add(key, pipeline);

                return pipeline;
            }

            catch
            {
                if (_fallbackGraphicsPipelines.Remove(key, out VulkanGraphicsPipeline? fallback))
                {
                    _vkGraphicsPipelines[key] = fallback;

                    return fallback;
                }

                throw;
            }

            finally
            {
                ownedFragmentBinary?.Dispose();
                ownedVertexBinary?.Dispose();
            }
        }

        private VulkanGraphicsPipeline GetOrCreateContractPipeline(
            GraphicsVertexLayout                vertexLayout,
            RenderPass                          renderPass,
            GraphicsPipelineContractDescription description,
            GraphicsPolygonMode                 polygonMode = GraphicsPolygonMode.Fill,
            GraphicsPrimitiveTopology           topology = GraphicsPrimitiveTopology.TriangleList
            )
        {
            if (description.ShaderModules.Count != 2
                || description.ShaderModules.Any(static module => module.Stage is not (ShaderStage.Vertex or ShaderStage.Fragment)))
                throw new NotSupportedException(
                    "The current Vulkan graphics runtime supports contract pipelines with vertex and fragment stages only."
                    );

            string identity = $"{description.ConfigurationFingerprint}|vertex:{vertexLayout.GetHashCode()}|renderpass:{renderPass.Handle}|pm:{(int)polygonMode}|top:{(int)topology}";
            PipelineKey key = new(vertexLayout, identity, description);
            if (_vkGraphicsPipelines.TryGetValue(key, out VulkanGraphicsPipeline? cached))
                return cached;

            VulkanPipelineLayout nativeLayout;
            bool createdLayout = false;
            if (!_contractLayouts.TryGetValue(description.Layout.Fingerprint, out nativeLayout!))
            {
                nativeLayout = new VulkanPipelineLayout(
                    _vkContext.Api,
                    _device.NativeDevice.LogicalDevice,
                    description.Layout
                    );
                _contractLayouts.Add(description.Layout.Fingerprint, nativeLayout);
                createdLayout = true;
            }

            GraphicsShaderModuleDescription vertexDescription = description.ShaderModules
                .Single(static module => module.Stage == ShaderStage.Vertex);
            GraphicsShaderModuleDescription fragmentDescription = description.ShaderModules
                .Single(static module => module.Stage == ShaderStage.Fragment);
            CompiledShaderArtifact vertexArtifact = _artifactResolver(vertexDescription.Artifact);
            CompiledShaderArtifact fragmentArtifact = _artifactResolver(fragmentDescription.Artifact);
            VulkanShaderBinary? vertexBinary = null;
            VulkanShaderBinary? fragmentBinary = null;
            try
            {
                vertexBinary = new VulkanShaderBinary(
                    _vkContext.Api,
                    _device.NativeDevice.LogicalDevice,
                    vertexDescription,
                    vertexArtifact,
                    _logger
                    );
                fragmentBinary = new VulkanShaderBinary(
                    _vkContext.Api,
                    _device.NativeDevice.LogicalDevice,
                    fragmentDescription,
                    fragmentArtifact,
                    _logger
                    );
                VulkanGraphicsPipeline pipeline = new(
                    _vkContext.Api,
                    _device.NativeDevice.LogicalDevice,
                    renderPass,
                    vertexBinary.Handle,
                    fragmentBinary.Handle,
                    vertexLayout,
                    nativeLayout,
                    _logger,
                    vertexDescription.EntryPoint,
                    fragmentDescription.EntryPoint,
                    polygonMode: polygonMode
                    );
                if (_fallbackGraphicsPipelines.Remove(key, out VulkanGraphicsPipeline? previous))
                    RetirePipeline(previous);
                _vkGraphicsPipelines.Add(key, pipeline);

                return pipeline;
            }

            catch
            {
                if (createdLayout)
                {
                    _contractLayouts.Remove(description.Layout.Fingerprint);
                    // The layout was never published to an active pipeline, so it is
                    // safe to retire it on the render-context completion boundary.
                    RetireLayout(nativeLayout);
                }
                if (_fallbackGraphicsPipelines.Remove(key, out VulkanGraphicsPipeline? fallback))
                {
                    _vkGraphicsPipelines[key] = fallback;

                    return fallback;
                }

                throw;
            }

            finally
            {
                fragmentBinary?.Dispose();
                vertexBinary?.Dispose();
            }
        }

        private void DrainPendingPipelineInvalidations()
        {
            if (_pendingPipelineInvalidations.IsEmpty)
                return;

            while (_pendingPipelineInvalidations.TryDequeue(out string? path))
                ApplyPipelineInvalidation(path);
        }

        private void ApplyPipelineInvalidation(string vertexShaderPath)
        {
            // Dispose and remove all cached pipelines that use the given vertex shader.
            List<PipelineKey> affected = _vkGraphicsPipelines.Keys
                .Where(k => PipelineUsesShader(k.Pipeline, vertexShaderPath))
                .ToList();

            foreach (PipelineKey key in affected)
            {
                if (_vkGraphicsPipelines.Remove(key, out VulkanGraphicsPipeline? old))
                    _fallbackGraphicsPipelines[key] = old;
            }

            _logger.Info(LogCategory, LogContext,
                $"Pipeline invalidation applied for shader '{vertexShaderPath}' "
                + $"({affected.Count} pipeline(s) disposed)."
            );

            // Derive the paired fragment path for the invalidated vertex shader.
            string fragmentPath = vertexShaderPath.EndsWith(".vert", StringComparison.OrdinalIgnoreCase)
                ? $"{vertexShaderPath[..^5]}.frag"
                : vertexShaderPath;

            // If the bootstrap vertex shader was reloaded, recreate its VkShaderModule so
            // future pipeline creation reuses the new bytecode instead of the stale module.
            if (string.Equals(
                _vkVertexShaderArtifact.Name,
                vertexShaderPath,
                StringComparison.OrdinalIgnoreCase
                ))
            {
                _vkVertexShader.Dispose();
                _vkVertexShaderArtifact = _shaderResolver(vertexShaderPath, ShaderStage.Vertex);
                _vkVertexShader = new VulkanShaderBinary(
                    _vkContext.Api, _device.NativeDevice.LogicalDevice, _vkVertexShaderArtifact, _logger
                    );
                _logger.Info(LogCategory, LogContext,
                    $"Bootstrap vertex shader module updated: '{vertexShaderPath}'."
                );
            }

            // Similarly for the bootstrap fragment shader.
            if (string.Equals(
                _vkFragmentShaderArtifact.Name,
                fragmentPath,
                StringComparison.OrdinalIgnoreCase
                ))
            {
                _vkFragmentShader.Dispose();
                _vkFragmentShaderArtifact = _shaderResolver(fragmentPath, ShaderStage.Fragment);
                _vkFragmentShader = new VulkanShaderBinary(
                    _vkContext.Api, _device.NativeDevice.LogicalDevice, _vkFragmentShaderArtifact, _logger
                    );
                _logger.Info(LogCategory, LogContext,
                    $"Bootstrap fragment shader module updated: '{fragmentPath}'."
                );
            }
        }

        private static bool PipelineUsesShader(GraphicsPipelineDescription desc, string vertexShaderPath)
        {
            string? pipelinePath = desc switch
            {
                GraphicsShaderPipelineDescription  sd => sd.ShaderPath,
                GraphicsBlendedPipelineDescription bd => bd.ShaderPath,
                // Contract pipelines are artifact/program identified. The legacy
                // path invalidation is retained as a conservative compatibility
                // bridge until artifact-aware invalidation is fully active.
                GraphicsPipelineContractDescription => vertexShaderPath,
                _ => null
            };

            return string.Equals(
                pipelinePath,
                vertexShaderPath,
                StringComparison.OrdinalIgnoreCase
                );
        }

        private void RetirePipeline(VulkanGraphicsPipeline pipeline)
        {
            if (!pipeline.IsDisposed)
                _retiredPipelines.Add(new RetiredPipeline(pipeline));
        }

        private void RetireLayout(VulkanPipelineLayout layout)
        {
            _retiredLayouts.Add(new RetiredLayout(layout));
        }

        private void RetireCompletedResources()
        {
            // Keep retired native objects until the context's device-idle shutdown
            // barrier. Frame callbacks are not sufficient to prove that every
            // command buffer which captured a pipeline has stopped referencing it;
            // disposing here can invalidate a command buffer still being recorded.
            // The lists are drained by Dispose() after WaitIdle().
        }

        private readonly record struct PipelineKey(
            GraphicsVertexLayout        Layout,
            string                      Identity,
            GraphicsPipelineDescription Pipeline
            )
        {
            public PipelineKey(
                GraphicsVertexLayout        layout,
                GraphicsPipelineDescription pipeline,
                GraphicsPolygonMode         polygonMode,
                GraphicsPrimitiveTopology   topology
                )
                : this(layout, $"{(pipeline.ToString() ?? pipeline.GetType().FullName ?? pipeline.GetType().Name)}|pm:{(int)polygonMode}|top:{(int)topology}", pipeline)
            {
            }
        }
    }
}
