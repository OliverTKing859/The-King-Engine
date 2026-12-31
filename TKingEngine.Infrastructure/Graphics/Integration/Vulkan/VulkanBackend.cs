using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Infrastructure.Graphics.Backend;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.Settings;

using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan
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
        private readonly ILogger _logger;

        /// <summary>🪟 <i>Native OS window handle data for surface construction.</i></summary>
        private readonly PresentationDescription _surface;

        /// <summary>⚙️ <i>Backend-independent graphics configuration.</i></summary>
        private readonly GraphicsConfig          _graphicsConfig;

        /// <summary>📦 <i>Vulkan-specific API configuration.</i></summary>
        private readonly VulkanSettings          _settings;

        /// <summary>🌋 <i>Encapsulated Vulkan runtime orchestration context instance.</i></summary>
        private VulkanContext? _vkCoreContext;

        private CompiledShaderArtifact? _pendingVert;
        private CompiledShaderArtifact? _pendingFrag;
         
        private Func<string, ShaderStage, CompiledShaderArtifact>? _shaderResolver;
        private Func<ShaderArtifactId, CompiledShaderArtifact>?    _artifactResolver;

        /// <inheritdoc />
        public string Name => "Vulkan";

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

            this._surface        = surface;
            this._graphicsConfig = graphicsConfig;
            this._settings       = settings;
            this._logger         = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDERER BACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SubmitShaders(CompiledShaderArtifact vertexShader, CompiledShaderArtifact fragmentShader)
        {
            _pendingVert = vertexShader;
            _pendingFrag = fragmentShader;
        }

        public void AttachShaderResolver(
            Func<string,
            ShaderStage,
            CompiledShaderArtifact> resolver
            )
        {
            ArgumentNullException.ThrowIfNull(resolver);

            _shaderResolver = resolver;
        }

        public void AttachArtifactResolver(Func<ShaderArtifactId, CompiledShaderArtifact> resolver)
        {
            ArgumentNullException.ThrowIfNull(resolver);
            _artifactResolver = resolver;
        }

        public void BindFrameCompletionHandler(Action<ulong> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            _vkCoreContext?.BindFrameCompletionHandler(handler);
        }

        public void ReleaseResourceBindings()
            => _vkCoreContext?.ReleaseDescriptorResources();

        /// <summary>
        ///     🟢 Initializes the backend by constructing the underlying <see cref="VulkanContext"/> and allocating GPU objects.
        /// </summary>
        public void Initialize()
        {
            if (_pendingVert is null || _pendingFrag is null || _shaderResolver is null || _artifactResolver is null)
                throw new InvalidOperationException(
                    "Shader artifacts and both shader resolvers must be attached before Initialize."
                    );

            _vkCoreContext =
                new VulkanContext(
                _logger,
                _surface,
                _graphicsConfig,
                _settings,
                _pendingVert,
                _pendingFrag,
                 _shaderResolver,
                 _artifactResolver
                );
        }

        public GraphicsDevice? TryGetDevice()
            => _vkCoreContext?.Device;

        public GraphicsPresenter? TryGetPresenter()
            => _vkCoreContext?.Presenter;

        /// <inheritdoc/>
        public void RequestPipelineInvalidation(string vertexShaderLogicalPath)
            => _vkCoreContext?.RequestPipelineInvalidation(vertexShaderLogicalPath);

        // ════════════════════════════════════════════════════════════════════════════════
        // SURFACE RESIZE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⛓️ Triggers swapchain recreation on target window resize.
        /// </summary>
        public void Resize(GraphicsExtent2D extent)
        {
            _logger.Info(LogCategory.Vulkan, nameof(VulkanBackend),
                $"DIAGNOSTIC VULKAN BACKEND RESIZE | Timestamp={System.Diagnostics.Stopwatch.GetTimestamp()} | " +
                $"Width={extent.Width} | Height={extent.Height} | Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | " +
                $"ThreadId={Environment.CurrentManagedThreadId}"
            );
            _vkCoreContext?.RecreateSwapchain(extent);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND SHUTDOWN
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Shuts down the Vulkan rendering subsystem and disposes underlying GPU resources.
        /// </summary>
        public void Shutdown()
        {
            _vkCoreContext?.Dispose();

            _vkCoreContext = null;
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
