using TKingEngine.Abstractions.Core.Frame;
using TKingEngine.Abstractions.Core.Lifecycle;

using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Modules.Graphics.Render
{
    /// <summary>
    ///     🔄 Drives the engine render lifecycle and delegates
    ///     frame execution to the active renderer backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This component is graphics API agnostic and contains
    ///         no backend selection or graphics API specific logic.
    ///     </para>
    ///
    ///     <para>
    ///         A fully constructed <see cref="IRendererBackend"/>
    ///         instance is injected by the composition pipeline and
    ///         owned by this manager for its entire lifetime.
    ///     </para>
    ///
    ///     <para>
    ///         Layer:
    ///         TKingEngine.Modules.Graphics → TKingEngine.Abstractions
    ///     </para>
    /// </remarks>
    public sealed class RenderManager :
        IInitializable,
        IRenderable,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly ILogger            logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Render;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext = "Manager";

        // ═══ ⚙️ Graphic Backend
        private readonly IRendererBackend backend;

        // ═══ 🔄 Engine-level frame lifecycle — increments FrameId, creates FrameContext
        private readonly IFrameLifecycle frameLifecycle;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Initializes a new instance of the
        ///     <see cref="RenderManager"/> class.
        /// </summary>
        /// <param name="backend">
        ///     Fully configured renderer backend responsible for
        ///     executing all rendering operations.
        /// </param>
        /// <param name="frameLifecycle">
        ///     Engine frame lifecycle service responsible for
        ///     frame creation and synchronization.
        /// </param>
        /// <param name="logger">
        ///     Shared engine logger instance.
        /// </param>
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
                LogContext,
                "Initializing render manager."
            );

            backend.Initialize();

            logger.Info(
                LogCategory,
                LogContext,
                "Render manager initialization completed."
            );
        }

        // ════════════════════════════════════════════════════════════
        // RENDERABLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Render(
            double alpha
            )
        {
            // ═══ Begin a new engine frame and create the frame context
            FrameContext frameContext =
                frameLifecycle.BeginFrame((float)alpha);

            logger.Trace(
                LogCategory,
                LogContext,
                $"Frame | FrameId: {frameContext.FrameId}"
            );

            // ═══ Delegate rendering to the active backend
            backend.RenderFrame(
                frameContext
            );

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
                LogContext,
                "RenderManager disposed."
            );

            backend.Dispose();
        }
    }
}
