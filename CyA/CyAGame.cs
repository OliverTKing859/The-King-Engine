using TKingEngine.Abstractions.Core.Engine.Game;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input;

namespace CyA
{
    /// <summary>
    /// Main game implementation for "Create your Adventure".
    /// </summary>
    /// <remarks>
    /// This class represents the game layer and is executed by the engine runtime.
    /// It receives all required systems via the <see cref="IGameContext"/>.
    ///
    /// Responsibilities:
    /// <list type="bullet">
    /// <item>Handle game-specific initialization</item>
    /// <item>Process gameplay logic</item>
    /// <item>Consume engine systems such as <see cref="IInput"/></item>
    /// </list>
    ///
    /// The engine controls the lifecycle and invokes <see cref="Initialize"/> and <see cref="Update(float)"/>.
    /// </remarks>
    public sealed class CyAGame : IGame
    {
        // ════════════════════════════════════════════════════════════
        // LOGGER (ENGINE DI)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Logger instance for engine-level messages related to this game.
        /// Injected via <see cref="Initialize(IGameContext)"/> during initialization.
        /// </summary>
        private ILogger logger = null!;

        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Input system facade for querying input states and actions.
        /// Injected via <see cref="Initialize(IGameContext)"/> during initialization.
        /// </summary>
        private IInput input = null!;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="CyAGame"/> class.
        /// </summary>
        /// <remarks>
        /// Dependencies are injected later via <see cref="Initialize"/>.
        /// </remarks>
        public CyAGame() { }

        // ════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize(IGameContext context)
        {
            logger = context.Logger;
            input = context.Input;

            logger.Info("[GAME] Initialized successfully");
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Update(float deltaTime)
        {
            if (input.IsActionDoublePressed("Engine", "MoveUpDouble"))
            {
                logger.Info("Jump DOUBLE");
            }

            if (input.IsActionLongPressed("Engine", "MoveUpLong"))
            {
                logger.Info("Jump LONG");
            }

            if (input.IsActionPressed("Engine", "MoveForward"))
            {
                logger.Info("Go Go GO");
            }

            if (input.IsActionHeld("Engine", "MoveBackward"))
            {
                logger.Info("BACK");
            }

            if (input.IsActionHeld("Engine", "Debug"))
            {
                logger.Info("F3");
            }
        }
    }
}
