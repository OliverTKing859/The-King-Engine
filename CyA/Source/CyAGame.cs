using CyA.Source.Module.Input.Context;
using CyA.Source.Module.Input.Handle;

using TKingEngine.Abstractions.Core.Engine.Game;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Cursor;
using TKingEngine.Abstractions.Cursor.Enum;
using TKingEngine.Abstractions.Input;
using TKingEngine.Abstractions.Input.Action.Type;
using TKingEngine.Abstractions.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Input.Converter.Enum.Mouse;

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
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ LOGGER (ENGINE DI)
        private ILogger logger = null!;
        // ═══ Input
        private IInput input = null!;
        // ═══ Input Map
        private IInputRegistry registry = null!;
        // ═══ Input Context
        private IInputContextService inputContext = null!;
        // ═══ Cursor
        private ICursor? cursor;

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
            logger   = context.Logger;
            input    = context.Input;
            registry = context.InputRegistry;
            inputContext = context.InputContextService;

            cursor   = context.Cursor;

            // ════════════════════════════════════════════════════════════
            // GAMEPLAY MAP
            // ════════════════════════════════════════════════════════════
            var map = registry.CreateMap("Gameplay", priority: 50);

            map.Register("Jump", InputActionType.Pressed)
                .AddKey(KeyCode.Space);

            map.Register("Attack", InputActionType.Pressed)
                .AddMouse(MouseButton.Left);

            // ════════════════════════════════════════════════════════════
            // CONTEXT
            // ════════════════════════════════════════════════════════════
            inputContext.RegisterContext(
                InputContexts.Gameplay,
                "Gameplay",
                "Camera"
            );

            inputContext.RegisterContext(
                InputContexts.Inventory,
                "Gameplay",
                "Inventory"
            );

            inputContext.RegisterContext(
                InputContexts.Menu,
                "Menu"
            );

            inputContext.EnableContext(InputContexts.Gameplay);

            // Example for Future Context Input Layer
            // input.DisableContext(InputContexts.Gameplay);
            // input.EnableContext(InputContexts.Menu);

            logger.Info("GAME", "Initialized successfully");
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Update(float deltaTime)
        {
            if (input.IsActionHeld(EngineHandles.ToggleCursorLock))
                logger.Info("GAME", "Cursor Mode");

            if (input.IsActionHeld(EngineHandles.MoveForward))
                logger.Info("GAME", "GO");

            if (input.IsActionHeld(EngineHandles.MoveForward))
                logger.Info("GAME", "GO");

            if (input.IsActionHeld(EngineHandles.MoveBackward))
                logger.Info("GAME", "Back");

            if (input.IsActionHeld(EngineHandles.MoveLeft))
                logger.Info("GAME", "Left");

            if (input.IsActionHeld(EngineHandles.MoveRight))
                logger.Info("GAME", "Right");

            if (input.IsActionPressed(GameplayHandles.Jump))
                logger.Info("GAME", "Jump");

            if (input.IsActionPressed(GameplayHandles.Attack))
            {
                logger.Info("GAME", "Attack");

                if (cursor is not null)
                {
                    if (cursor.GetCursorMode() == CursorMode.Locked)
                    {
                        cursor.SetCursorMode(CursorMode.Visible);
                        logger.Info("GAME", "Cursor NORMAL");
                    }
                    else
                    {
                        cursor.SetCursorMode(CursorMode.Locked);
                        logger.Info("GAME", "Cursor LOCKED");
                    }
                }
            }

            if (input.IsActionDoublePressed(EngineHandles.MoveUpDouble))
                logger.Info("GAME", "DOUBLE JUMP");

            if (input.IsActionLongPressed(EngineHandles.MoveUpLong))
                logger.Info("GAME", "LONG JUMP");

            if (input.IsActionHeld(EngineHandles.Debug))
            {
                logger.Info("GAME", "F3");
            }
        }
    }
}
