using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Graphics.Backend;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;
using TKingEngine.Graphics.Integration.Vulkan.Settings;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Internal.Graphics.Config;

namespace TKingEngine.Graphics.Integration.Vulkan
{
    /// <summary>
    ///     🛠️ Concrete <b>Vulkan implementation</b> of <see cref="IGraphicsBackend"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as a bridge between the engine-agnostic rendering backend contract and the concrete
    ///         Vulkan system managed by <see cref="VulkanContext"/>.
    ///     </para>
    ///     <para>
    ///         Delegates all underlying Vulkan initialization, pipeline recording, and frame presentation tasks,
    ///         owning exclusively high-level lifecycle transitions.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IGraphicsBackend"/>
    ///         <seealso cref="VulkanContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class VulkanBackend : IGraphicsBackend
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly ILogger logger;

        /// <summary>🪟 <i>Native OS window handle data for surface construction.</i></summary>
        private readonly PresentationDescription surface;
        /// <summary>⚙️ <i>Backend-independent graphics configuration.</i></summary>
        private readonly GraphicsConfig          graphicsConfig;
        /// <summary>📦 <i>Vulkan-specific API configuration.</i></summary>
        private readonly VulkanSettings          settings;

        /// <summary>🌋 <i>Encapsulated Vulkan runtime orchestration context instance.</i></summary>
        private VulkanContext? vkCoreContext;

        private CompiledShaderArtifact? pendingVert;
        private CompiledShaderArtifact? pendingFrag;
         
        private Func<string, ShaderStage, CompiledShaderArtifact>? shaderResolver;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Stores construction-time surface, configuration, and logging dependencies without allocating GPU resources.
        /// </summary>
        /// <remarks>
        ///     Actual GPU initialization is deferred until <see cref="Initialize"/> is invoked by the engine lifecycle.
        /// </remarks>
        /// <param name="surface">🪟 <i>Native presentation target data.</i></param>
        /// <param name="graphicsConfig">⚙️ <i>Backend-independent presentation configuration.</i></param>
        /// <param name="settings">📦 <i>Vulkan-specific API configuration.</i></param>
        /// <param name="logger">🖨️ <i>Logging interface instance.</i></param>
        public VulkanBackend(
            PresentationDescription surface,
            GraphicsConfig          graphicsConfig,
            VulkanSettings          settings,
            ILogger                 logger
        )
        {
            ArgumentNullException.ThrowIfNull(graphicsConfig);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(logger);

            this.surface        = surface;
            this.graphicsConfig = graphicsConfig;
            this.settings       = settings;
            this.logger         = logger;
        }

        /// <inheritdoc />
        public string Name => "Vulkan";

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDERER BACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SubmitShaders(CompiledShaderArtifact vertexShader, CompiledShaderArtifact fragmentShader)
        {
            pendingVert = vertexShader;
            pendingFrag = fragmentShader;
        }

        public void AttachShaderResolver(
            Func<string,
            ShaderStage,
            CompiledShaderArtifact> resolver)
        {
            ArgumentNullException.ThrowIfNull(resolver);

            shaderResolver = resolver;
        }

        public void BindFrameCompletionHandler(Action<ulong> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            vkCoreContext?.BindFrameCompletionHandler(handler);
        }

        public void ReleaseResourceBindings()
            => vkCoreContext?.ReleaseDescriptorResources();

        /// <summary>
        ///     🟢 Initializes the backend by constructing the underlying <see cref="VulkanContext"/> and allocating GPU objects.
        /// </summary>
        public void Initialize()
        {
            if (pendingVert is null || pendingFrag is null || shaderResolver is null)
                throw new InvalidOperationException("SubmitShaders and AttachShaderResolver must be called before Initialize.");

            vkCoreContext =
                new VulkanContext(
                logger,
                surface,
                graphicsConfig,
                settings,
                pendingVert,
                pendingFrag,
                shaderResolver
            );
        }

        public GraphicsDevice? TryGetDevice()
            => vkCoreContext?.Device;

        public GraphicsPresenter? TryGetPresenter()
            => vkCoreContext?.Presenter;

        /// <inheritdoc/>
        public void RequestPipelineInvalidation(string vertexShaderLogicalPath)
            => vkCoreContext?.RequestPipelineInvalidation(vertexShaderLogicalPath);

        // ════════════════════════════════════════════════════════════════════════════════
        // SURFACE RESIZE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⛓️ Triggers swapchain recreation on target window resize.
        /// </summary>
        public void Resize(GraphicsExtent2D extent)
        {
            logger.Info(LogCategory.Vulkan, nameof(VulkanBackend),
                $"DIAGNOSTIC VULKAN BACKEND RESIZE | Timestamp={System.Diagnostics.Stopwatch.GetTimestamp()} | " +
                $"Width={extent.Width} | Height={extent.Height} | Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | " +
                $"ThreadId={Environment.CurrentManagedThreadId}");
            vkCoreContext?.RecreateSwapchain(extent);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND SHUTDOWN
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Shuts down the Vulkan rendering subsystem and disposes underlying GPU resources.
        /// </summary>
        public void Shutdown()
        {
            vkCoreContext?.Dispose();

            vkCoreContext = null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases resources held by the backend by executing <see cref="Shutdown"/>.
        /// </summary>
        public void Dispose()
            => Shutdown();
    }
}
