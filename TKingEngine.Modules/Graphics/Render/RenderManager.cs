using TKingEngine.Abstractions.Engine.Core.Frame;
using TKingEngine.Abstractions.Engine.Core.Lifecycle;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Modules.Graphics.Render
{
    /// <summary>
    /// Drives the per-frame render lifecycle and delegates to
    /// the injected <see cref="IRendererBackend"/>.
    /// </summary>
    /// <remarks>
    /// API-agnostic. Knows nothing about Vulkan, OpenGL, or any backend
    /// selection logic. Receives a fully constructed backend from
    /// <see cref="RendererModule"/> via the Activate phase.
    ///
    /// Layer: TKingEngine.Modules.Graphic → TKingEngine.Abstractions
    /// </remarks>
    public sealed class RenderManager : IInitializable, IRenderable, IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Graphic Backend
        private readonly IRendererBackend backend;

        // ═══ Engine-level frame lifecycle — increments FrameId, creates FrameContext
        private readonly IFrameLifecycle frameLifecycle;

        // ═══ Engine logger
        private readonly ILogger logger;
        // ═══ Engine Logger Category
        private const string LogCategory = "RENDER:Manager";

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes the render manager with a pre-constructed backend.
        /// No GPU resources are created here.
        /// </summary>
        /// <param name="backend">
        /// Fully wired graphics backend produced by <see cref="IRendererBackendFactory"/>.
        /// Owned by this manager — disposed when the manager is disposed.
        /// </param>
        /// <param name="logger">Shared engine logger.</param>
        public RenderManager(
            IRendererBackend backend,
            IFrameLifecycle  frameLifecycle,
            ILogger          logger
            )
        {
            this.backend        = backend;
            this.frameLifecycle = frameLifecycle;
            this.logger         = logger;
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZABLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize()
        {
            logger.Info(
                LogCategory,
                "RenderManager is being initialized"
            );

            backend.Initialize();

            logger.Info(
                LogCategory,
                "RenderManager ready"
            );
        }

        // ════════════════════════════════════════════════════════════
        // RENDERABLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Render(double alpha)
        {
            // ═══ Begin the engine frame — increments FrameId, snapshots DeltaTime
            FrameContext frameContext = frameLifecycle.BeginFrame((float)alpha);

            logger.Debug(
                LogCategory,
                $"Frame | FrameId: {frameContext.FrameId}"
            );

            // ═══ Delegate rendering to the active backend
            backend.RenderFrame(frameContext);

            // ═══ Signal end of frame — reserved for future cleanup hooks
            frameLifecycle.EndFrame();
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSABLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                "RenderManager disposed."
            );

            backend.Dispose();
        }
    }
}
