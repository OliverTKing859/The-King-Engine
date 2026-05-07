using CyA.Source.Module.Input.Context;
using CyA.Source.Module.Input.Handle;
using TKingEngine.Abstractions.Core.Engine.Game;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input;
using TKingEngine.Abstractions.Input.Enums.ActionType;
using TKingEngine.Abstractions.Input.Enums.Control.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Control.Mouse;

namespace CyA.Source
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

        private IInputRegistry registry = null!;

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
            registry = context.InputRegistry;

            var map = registry.CreateMap("Gameplay", priority: 50);

            map.Register("Jump", InputActionType.Pressed)
                .AddKey(KeyCode.Space);

            map.Register("Attack", InputActionType.Pressed)
                .AddMouse(MouseButton.Left);

            registry.RegisterContext(InputContexts.Gameplay, "Gameplay", "Camera");
            registry.RegisterContext(InputContexts.Inventory, "Gameplay", "Inventory");
            registry.RegisterContext(InputContexts.Menu, "Menu");

            input.EnableContext(InputContexts.Gameplay);

            // Example for Future Context Input Layer
            // input.DisableContext(InputContexts.Gameplay);
            // input.EnableContext(InputContexts.Menu);

            logger.Info("[GAME] Initialized successfully");
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Update(float deltaTime)
        {

            if (input.IsActionHeld(EngineHandles.MoveForward))
                logger.Info("GO");

            if (input.IsActionHeld(EngineHandles.MoveBackward))
                logger.Info("Back");

            if (input.IsActionHeld(EngineHandles.MoveLeft))
                logger.Info("Left");

            if (input.IsActionHeld(EngineHandles.MoveRight))
                logger.Info("Right");

            if (input.IsActionPressed(GameplayHandles.Jump))
                logger.Info("Jump");

            if (input.IsActionPressed(GameplayHandles.Attack))
                logger.Info("Attack");

            if (input.IsActionDoublePressed(EngineHandles.MoveUpDouble))
                logger.Info("DOUBLE JUMP");

            if (input.IsActionLongPressed(EngineHandles.MoveUpLong))
                logger.Info("LONG JUMP");

            if (input.IsActionHeld(EngineHandles.Debug))
                logger.Info("F3");
        }
    }
}
