using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     🧠 <b>High-level manager</b> responsible for coordinating the graphics render lifecycle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Coordinates initialization, frame rendering, and disposal by delegating
    ///         each lifecycle operation to the corresponding supplied graphics operation.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 The manager itself does not implement the delegated graphics operations.
    ///         Instead, the required operations are supplied through the constructor and
    ///         invoked during their respective lifecycle stages.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Lifecycle flow:</i>
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Initialize"/></term>
    ///                 <description>🟢 <i>Invokes the supplied initialization operation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Render"/></term>
    ///                 <description>🖥️ <i>Invokes the supplied rendering operation for the current frame.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Invokes the supplied disposal operation.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Implemented lifecycle contract:</i>
    ///         <seealso cref="IRendererManager"/>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="IRenderable"/>
    ///     </para>
    /// </remarks>
    internal sealed class RendererManager : IRendererManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance used for diagnostic messaging.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📑 <i>Logging Category associated with graphics operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Render;
        /// <summary>🧭 <i>Logging Context identifier for the manager module.</i></summary>
        private static readonly string      LogContext = "Manager";

        /// <summary>🟢 <i>Initialization operation delegated to the graphics implementation.</i></summary>
        private readonly Action initialize;
        /// <summary>🖥️ <i>Frame rendering operation delegated to the graphics implementation.</i></summary>
        private readonly Action<FrameContext> render;
        /// <summary>🧹 <i>Disposal operation delegated to the graphics implementation.</i></summary>
        private readonly Action dispose;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 <b>Initializes a new instance</b> of the <see cref="RendererManager"/> class.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         ⚙️ Receives the lifecycle operations and logging service required
        ///         by the manager through its constructor dependencies.
        ///     </para>
        /// </remarks>
        /// <param name="initialize">🟢 <i>Initialization operation invoked during <see cref="Initialize"/>.</i></param>
        /// <param name="render">🖥️ <i>Frame rendering operation invoked during <see cref="Render"/>.</i></param>
        /// <param name="dispose">🧹 <i>Disposal operation invoked during <see cref="Dispose"/>.</i></param>
        /// <param name="logger">🖨️ <i>Logger used for manager diagnostic messages.</i></param>
        public RendererManager(
            Action               initialize,
            Action<FrameContext> render,
            Action               dispose,
            ILogger              logger
            )
        {
            ArgumentNullException.ThrowIfNull(initialize);
            ArgumentNullException.ThrowIfNull(render);
            ArgumentNullException.ThrowIfNull(dispose);
            ArgumentNullException.ThrowIfNull(logger);

            this.initialize = initialize;
            this.render = render;
            this.dispose = dispose;
            this.logger = logger;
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

            initialize();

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
        public void Render(FrameContext frameContext)
        {
            logger.Trace(
                LogCategory,
                LogContext,
                $"Frame | FrameId: {frameContext.FrameId}"
            );

            // ═══ Delegate rendering to the active backend
            render(frameContext);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSABLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            dispose();

            logger.Info(
                LogCategory,
                LogContext,
                "RenderManager disposed."
            );
        }
    }
}
