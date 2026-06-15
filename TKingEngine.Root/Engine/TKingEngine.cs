using TKingEngine.Abstractions.Engine.Core.Game;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Modules.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Core.Engine.Loop;

using TKingEngine.Root.Engine.Logging;

namespace TKingEngine.Root.Engine
{
    /// <summary>
    ///     Entry point and outermost shell of the TKingEngine runtime.
    ///     Owns the <see cref="EngineLoop"/> and exposes the two public surfaces
    ///     a host application ever needs: <see cref="Run"/> and <see cref="Start"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The engine is constructed exclusively through <see cref="Bootstrapper.Create"/>.
    ///         Direct instantiation is intentionally restricted to keep the wiring
    ///         logic centralised in the bootstrapper.
    ///     </para>
    ///     <para>
    ///         Layer dependency: <c>TKingEngine.Root</c> → <c>TKingEngine.Core</c>.
    ///         This class must not reference any infrastructure or module assembly directly.
    ///     </para>
    /// </remarks>
    public sealed class TKingEngine
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ The loop drives the window, update, and render ticks for the entire session.
        private readonly EngineLoop loop;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the engine with a fully configured <see cref="EngineLoop"/>.
        /// </summary>
        /// <param name="loop">
        ///     The pre-wired loop produced by <see cref="Bootstrapper.Create"/>.
        ///     Must not be <see langword="null"/>.
        /// </param>
        public TKingEngine(EngineLoop loop)
        {
            this.loop = loop;
        }

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Starts the native window and blocks until the window is closed.
        /// </summary>
        /// <remarks>
        ///     Delegates directly to <see cref="EngineLoop.Run"/>, which registers
        ///     window callbacks and enters the platform event loop.
        /// </remarks>
        public void Run() => loop.Run();

        /// <summary>
        ///     Convenience factory that bootstraps a fully wired engine for <paramref name="game"/>
        ///     and immediately starts it.
        /// </summary>
        /// <param name="game">
        ///     The game implementation to run.
        ///     <see cref="Bootstrapper.Create"/> calls <see cref="IGame.Initialize"/> before
        ///     this method returns.
        /// </param>
        /// <remarks>
        ///     Equivalent to:
        ///     <code>
        ///         Bootstrapper.Create(game).Run();
        ///     </code>
        ///     Prefer this overload for simple host applications that have no need to
        ///     inspect or extend the engine instance before starting it.
        /// </remarks>
        public static void Start(IGame game)
        {
            ILogger logger = EngineLogging.CreateDevelopmentLogger();

            var engine = new EngineOrchestrator(logger).Build(game);

            // ═══ Future
            // ═══ optional hooks
            // ═══ engine.DebugMode

            engine.Run();
        }
    } 
}