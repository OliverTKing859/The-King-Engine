using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Renderer;
using TKingEngine.API.Module.Shader;

using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Mesh.Contracts;
using TKingEngine.Modules.Texture.Contracts;

using TKingEngine.Internal.Shader.Binary;

using TKingEngine.Core.Module;
using TKingEngine.Core.Services;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Shader.Artifacts;

using TKingEngine.Modules.Renderer.Facade;
using TKingEngine.Modules.Renderer.Manager;
using TKingEngine.Modules.Renderer.Config;
using TKingEngine.Modules.Renderer.Contracts;
using TKingEngine.Modules.Assets.Contracts;

namespace TKingEngine.Modules.Renderer
{
    /// <summary>
    ///     Connects the graphics frame submission adapter to the engine render lifecycle.
    /// </summary>
    /// <remarks>
    ///     This module wires the render bridge between the game frame preparation path
    ///     and the graphics backend.
    /// </remarks>
    internal sealed class RendererModule : IModule, IRendererContract
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger instance used for graphic module lifecycle diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category associated with root-level engine module operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifier for the graphic module.</i></summary>
        private static readonly string      LogContext  = nameof(RendererModule);
        /// <summary>Asset access used to preload engine-owned overlay shaders during Activate.</summary>
        private IAssets? _engineAssets;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => "Renderer";
        public IReadOnlyCollection<string> Dependencies { get; } = ["Assets", "Graphics", "Mesh", "Shader", "Texture"];
        public TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => Manager is not null && Manager.RequiresRenderDisposal
                ? TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Render
                : TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Platform;

        public IRendererManager Manager { get; private set; } = null!;

        public RendererFacade Facade { get; private set; } = null!;

        internal RendererConfig Settings { get; private set; } = new();

        public IRenderer Renderer => Facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RendererModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this._logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        public void Build()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            Manager = new RendererManager(_logger);
            Facade = new RendererFacade(Manager);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public void Configure()
        {
            if (Settings.Hz < 0 || double.IsNaN(Settings.Hz) || double.IsInfinity(Settings.Hz))
                throw new InvalidOperationException("Renderer.Hz must be zero or a finite positive value.");

            _logger.Debug(
                LogCategory,
                LogContext,
                "Config skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Wire(IModuleContext modules, IServiceContext services)
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            ArgumentNullException.ThrowIfNull(services);

            Manager.AttachThreadingContext(services.Get<IEngineThreadingContext>());
            Manager.Attach(modules.Get<TKingEngine.Modules.Graphics.GraphicsModule>().Manager);
            Manager.AttachMeshDataCapture(
                modules.GetContract<IMeshRenderDataProvider>().CaptureRenderData);
            Manager.AttachMeshBindingFactory(
                modules.GetContract<IMeshRenderDataProvider>().CreateBinding
            );
            Manager.AttachTextureDataCapture(
                modules.GetContract<ITextureRenderDataProvider>().CaptureRenderData);
            Manager.AttachMaterialResourceSetFactory(
                modules.GetContract<ITextureRenderDataProvider>().CreateResourceSet
            );
            IShaderBinarySource shaderSource = modules.GetContract<IShaderBinarySource>();
            Manager.AttachShaderArtifactResolver(shaderSource.Require);
            Manager.AttachShaderArtifactIdResolver(id =>
                shaderSource.TryGetArtifact(id, out CompiledShaderArtifact artifact)
                    ? artifact : null);
            IGraphicsDebugState graphics = modules.GetContract<IGraphicsDebugState>();
            Manager.AttachVertexDebugSource(
                () => graphics.VerticesEnabled);
            Manager.AttachIndexDebugSource(
                () => graphics.IndicesEnabled);
            Manager.AttachTextureStateSource(
                () => graphics.TexturesEnabled);

            _engineAssets = modules.GetContract<IAssetsContract>().Assets;
            Manager.AttachDiagnosticsSink(services.Get<IEngineDiagnosticsSink>());
            Manager.AttachOverlayFrameSource(modules.GetContract<IOverlayFrameSource>());

            _logger.Info(
                LogCategory,
                LogContext,
                "Wire completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Validate()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Validating renderer module."
            );

            if (Manager is null)
                throw new InvalidOperationException(
                    "The renderer module was not built."
            );

            if (Facade is null)
                throw new InvalidOperationException(
                    "The renderer facade was not built."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Activate()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Renderer activation delegated to Graphics."
            );

            LoadEngineOverlayShaders();
        }

        private void LoadEngineOverlayShaders()
        {
            if (_engineAssets is null)
            {
                _logger.Error(LogCategory, LogContext,
                    "Cannot preload engine overlay shaders: asset system not available.");
                return;
            }

            try
            {
                _engineAssets.Load<IShader>("engine://shaders/imgui/imgui.vert");
                _engineAssets.Load<IShader>("engine://shaders/imgui/imgui.frag");
                _engineAssets.Load<IShader>("engine://shaders/ddebug/markers.vert");
                _engineAssets.Load<IShader>("engine://shaders/ddebug/markers.frag");
                _engineAssets.Load<IShader>("engine://shaders/ddebug/triangle-edges.vert");
                _engineAssets.Load<IShader>("engine://shaders/ddebug/triangle-edges.frag");
                _engineAssets.Load<IShader>("engine://shaders/untextured/untextured.vert");
                _engineAssets.Load<IShader>("engine://shaders/untextured/untextured.frag");

                _logger.Info(LogCategory, LogContext, "Engine overlay shaders loaded.");
            }
            catch (FileNotFoundException ex)
            {
                throw new InvalidOperationException(
                    "Engine overlay shaders could not be found in the engine asset mount. " +
                    "Ensure 'engine-assets/base/shaders/imgui/' is present in the output directory.",
                    ex);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            _logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
            );

            registry.RegisterRender(Manager);
            registry.RegisterFramePreparer(Manager);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Shutdown()
            => Manager?.Shutdown();

        public void Disposed()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager?.Dispose();
            Manager = null!;
            Facade  = null!;
            _engineAssets = null;

            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }

        IRenderer IRendererContract.Renderer => Renderer;
        public double RenderRateHz => Settings.Hz;
    }
}
