using TKingEngine.Abstractions.Core.Frame;
using TKingEngine.Abstractions.Core.Lifecycle;

using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Modules.Graphics.Render
{
    /// <summary>
    ///     🧠 <b>High-level manager</b> responsible for driving the <b>engine render lifecycle</b> and delegating graphics execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Operates as an API-agnostic coordinator between the core loop and backend infrastructure,
    ///         handling initialization, per-frame processing, and resource teardown without exposing driver specifics.
    ///     </para>
    ///
    ///     <para>
    ///         The <b>render lifecycle flow</b> proceeds sequentially across operations:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Initialize"/></term>
    ///                 <description>🟢 <i>Initializes the active renderer backend.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Render"/></term>
    ///                 <description>🖥️ <i>Begins a frame cycle, delegates rendering to the backend, and closes the cycle.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Delegates backend shutdown and resource cleanup.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces &amp; classes:</i>
    ///         <seealso cref="IRendererBackend"/>
    ///         <seealso cref="IEngineFrameCycle"/>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="IRenderable"/>
    ///     </para>
    /// </remarks>
    public sealed class RenderManager :
        IInitializable,
        IRenderable,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance used for diagnostic messaging.</i></summary>
        private readonly ILogger            logger;
        /// <summary>📑 <i>Logging Category associated with graphics operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Render;
        /// <summary>🧭 <i>Logging Context identifier for the manager module.</i></summary>
        private static readonly string      LogContext = "Manager";

        /// <summary>🛠️ <i>Active low-level graphics API backend instance.</i></summary>
        private readonly IRendererBackend  backend;

        /// <summary>🔄 <i>Engine frame lifecycle service managing timing and contexts.</i></summary>
        private readonly IEngineFrameCycle frameLifecycle;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="RenderManager"/> class with required dependencies.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Receives renderer backend, frame lifecycle service,
        ///         and logging dependencies through dependency injection.
        ///     </para>
        /// </remarks>
        /// <param name="backend">🛠️ <i>Fully configured renderer backend executing low-level draw calls.</i></param>
        /// <param name="frameLifecycle">🔄 <i>Frame lifecycle manager driving frame creation and teardown.</i></param>
        /// <param name="logger">🖨️ <i>Logging service instance used for engine diagnostics.</i></param>
        public RenderManager(
            IRendererBackend  backend,
            IEngineFrameCycle frameLifecycle,
            ILogger           logger
            )
        {
            this.backend        = backend;
            this.frameLifecycle = frameLifecycle;
            this.logger         = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZABLE
        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDERABLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Render(double alpha)
        {
            // ═══ Begin a new engine frame and create the frame context
            FrameContext frameContext = frameLifecycle.BeginFrame();

            logger.Trace(
                LogCategory,
                LogContext,
                $"Frame | FrameId: {frameContext.FrameId}"
            );

            // ═══ Delegate rendering to the active backend
            backend.RenderFrame(frameContext);

            // ═══ Signal end of frame — reserved for future cleanup hooks
            frameLifecycle.EndFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSABLE
        // ════════════════════════════════════════════════════════════════════════════════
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
