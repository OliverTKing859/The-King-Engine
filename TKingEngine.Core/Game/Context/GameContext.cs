using TKingEngine.Abstractions.Engine.Core.Game;
using TKingEngine.Abstractions.Engine.Core.Game.Context;
using TKingEngine.Abstractions.Engine.Core.Time;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Module.Cursor;
using TKingEngine.Abstractions.Engine.Module.Input;

namespace TKingEngine.Core.Game.Context
{
    /// <summary>
    ///     Immutable context object passed to <see cref="IGame.Initialize"/> that gives
    ///     game-layer code access to the engine services it is permitted to consume.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="GameContext"/> is deliberately narrower than
    ///         <see cref="Engine.Context.EngineContext"/>: it exposes only the services
    ///         that game code should interact with (<see cref="Logger"/>, <see cref="Input"/>,
    ///         <see cref="Time"/>), keeping the game layer decoupled from window management,
    ///         the event bus, and internal engine services.
    ///     </para>
    ///     <para>
    ///         Implements <see cref="IGameContext"/> from <c>TKingEngine.Abstractions</c>
    ///         so the game assembly never references <c>TKingEngine.Core</c> directly.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Core</c>.
    ///         Depends on interfaces from <c>TKingEngine.Abstractions</c> only.
    ///     </para>
    ///     
    ///     ⚠️ Main-thread only.
    ///     Exposes runtime services intended for gameplay execution on the engine thread.
    /// </remarks>
    public sealed class GameContext : IGameContext
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ILogger              Logger { get; }

        /// <inheritdoc />
        public IInput               Input { get; }

        /// <inheritdoc />
        public IInputRegistry       InputRegistry { get; }

        /// <inheritdoc />
        public IInputContextService InputContextService { get; }

        /// <inheritdoc />
        public ICursor?             Cursor { get; }

        /// <inheritdoc />
        public ITime                Time { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the game context with all runtime services exposed
        ///     to the game layer.
        /// </summary>
        /// <param name="logger">
        ///     Engine logger used for gameplay diagnostics, warnings,
        ///     and runtime information.
        /// </param>
        /// <param name="input">
        ///     Query-only input interface for reading keyboard, mouse,
        ///     and gamepad state during gameplay execution.
        /// </param>
        /// <param name="inputRegistry">
        ///     Registration interface used during
        ///     <see cref="IGame.Initialize"/> to create bindings,
        ///     maps, and input actions.
        /// </param>
        /// <param name="inputContextService">
        ///     Runtime input-context controller used to switch between
        ///     gameplay, UI, inventory, and other active input layers.
        /// </param>
        /// <param name="cursor">
        ///     Optional cursor control service for visibility and lock-state
        ///     management.
        /// </param>
        /// <param name="time">
        ///     Variable-step frame timing service providing delta time
        ///     and frame counters for the current runtime session.
        /// </param>
        public GameContext(
            ILogger              logger,
            IInput               input,
            IInputRegistry       inputRegistry,
            IInputContextService inputContextService,
            ICursor?             cursor,
            ITime                time
            )
        {
            Logger = logger;

            Input               = input;
            InputRegistry       = inputRegistry;
            InputContextService = inputContextService;

            Cursor = cursor;

            Time = time;
        }
    }
}
