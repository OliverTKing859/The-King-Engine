using TKingEngine.Abstractions.Cursor;
using TKingEngine.Abstractions.Engine.Core.Time;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Runtime.Game;
using TKingEngine.Abstractions.Input;

namespace TKingEngine.Core.Game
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
    /// </remarks>
    public sealed class GameContext : IGameContext
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ILogger Logger { get; }

        /// <inheritdoc />
        public IInput Input { get; }

        /// <inheritdoc />
        public IInputRegistry InputRegistry { get; }

        /// <inheritdoc />
        public IInputContextService InputContextService { get; }

        /// <inheritdoc />
        public ICursor? Cursor { get; }

        /// <inheritdoc />
        public ITime Time { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the game context with all required engine services.
        /// </summary>
        /// <param name="logger">Engine logger forwarded to the game layer.</param>
        /// <param name="input">Input abstraction polled each pre-tick phase.</param>
        /// <param name="time">Variable-step frame timing for the current session.</param>
        public GameContext(
            ILogger logger,
            IInput input,
            IInputRegistry inputRegistry,
            IInputContextService inputContextService,
            ICursor? cursor,
            ITime time
            )
        {
            Logger = logger;

            Input = input;
            InputRegistry = inputRegistry;
            InputContextService = inputContextService;

            Cursor = cursor;

            Time = time;
        }
    }
}
