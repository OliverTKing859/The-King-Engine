using TKingEngine.Abstractions.Game;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Core.Loop;
using TKingEngine.Root.Engine.Config.Logging;

namespace TKingEngine.Root.Engine
{
    /// <summary>
    ///     🧱 <b>Outermost shell and runtime entry point</b> of the engine.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This wrapper owns the centralized <see cref="EngineLoop"/> and exposes the primary public 
    ///         control points required to initialize and run the host application.
    ///     </para>
    ///     <para>
    ///         The class is built exclusively through the bootstrapping framework. Direct construction 
    ///         outside the bootstrapper layout is restricted to maintain a clean composition boundary.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Layer Dependency:</b> The root assembly references core logic layers but must 
    ///         never hold direct reference dependencies to specific infrastructure implementations.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="EngineBootstrap"/>
    ///         <seealso cref="EngineLoop"/>
    ///     </para>
    /// </remarks>
    public sealed class TKingEngine
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 <i>Main execution loop driving window updates, telemetry, and rendering cycles.</i></summary>
        private readonly EngineLoop loop;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="TKingEngine"/> class.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This receives the active pipeline loop already constructed and wired by 
        ///         the bootstrap loader.
        ///     </para>
        /// </remarks>
        /// <param name="loop">🔄 <i>The pre-wired update execution engine loop.</i></param>
        public TKingEngine(EngineLoop loop)
        {
            this.loop = loop;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Starts the native window interface and blocks until a close state is reached.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This method delegates execution directly to the underlying runtime loop. It hooks 
        ///         the window pipeline and keeps control of the thread until module shutdown.
        ///     </para>
        ///     <para>
        ///         ⛔ Main-Thread <b>ONLY</b>.
        ///     </para>
        /// </remarks>
        public void Run() => loop.Run();

        /// <summary>
        ///     🚀 Bootstraps a fully wired engine instance and immediately initiates runtime execution.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This represents a convenience helper route for host backends. It instantiates default 
        ///         diagnostic logging systems, executes the bootstrap process, and triggers the main-thread update loop.
        ///     </para>
        ///     <para>
        ///         ⛔ Main-Thread <b>ONLY</b>.
        ///     </para>
        /// </remarks>
        /// <param name="game">🎮 <i>The user game application instance to configure and run.</i></param>
        public static void Start(IGameApplication game)
        {
            ILogger logger = ConfigEngineLogging.CreateDevelopmentLogger();

            var engine = new EngineBootstrap(logger).Build(game);

            // ═══ Future
            // ═══ optional hooks
            // ═══ engine.DebugMode

            engine.Run();
        }
    } 
}