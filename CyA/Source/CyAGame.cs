using CyA.Source.Module.Input.Context;
using CyA.Source.Module.Input.Handle;
using TKingEngine.Abstractions.Core.Frame;
using TKingEngine.Abstractions.Core.Game.Context;
using TKingEngine.Abstractions.Core.Lifecycle;
using TKingEngine.Abstractions.Game;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Cursor.API;
using TKingEngine.Abstractions.Module.Cursor.Modes;
using TKingEngine.Abstractions.Module.Input.Action.Type;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;

namespace CyA.Source
{
    /// <summary>
    ///     Main game implementation for "Create your Adventure".
    /// </summary>
    /// <remarks>
    ///     This class represents the game layer and is executed by the engine runtime.
    ///     It receives all required systems via the <see cref="IGameServices"/>.
    ///
    ///     Responsibilities:
    ///     <list type="bullet">
    ///         <item>Handle game-specific initialization</item>
    ///         <item>Process gameplay logic</item>
    ///         <item>Consume engine systems such as <see cref="IInput"/></item>
    ///     </list>
    ///
    ///     The engine controls the lifecycle and invokes <see cref="LoadServices"/> and <see cref="Update(float)"/>.
    /// </remarks>
    public sealed class CyAGame :
        IGameApplication,
        IInitializable,
        IPreTickable,
        ITickable,
        IFixedTickable,
        IPostTickable,
        IRenderable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private ILogger                     logger      = null!;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Game;
        // ═══ Logging Context
        private static readonly string      LogContext  = "CyA";

        // ═══ Input
        private IInput   input  = null!;

        // ═══ Cursor
        private ICursor? cursor = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="CyAGame"/> class.
        /// </summary>
        /// <remarks>
        ///     Dependencies are injected later via <see cref="LoadServices"/>.
        /// </remarks>
        public CyAGame()
        {}

        // ════════════════════════════════════════════════════════════════════════════════
        // GAME - INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void LoadServices(IGameServices context)
        {

            logger       = context.Logger;

            input        = context.Input;

            cursor       = context.Cursor;

            // ════════════════════════════════════════════════════════════════════════════════
            // GAMEPLAY MAP
            // ════════════════════════════════════════════════════════════════════════════════

            logger.Info(
                LogCategory.Game,
                LogContext,
                input.GetType().FullName ?? input.GetType().Name
            );

            var map = input.CreateMap("Gameplay", 50);

            map.Register("MoveForward", InputActionType.Pressed)
                .AddKey(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.W)
                .AddAxis(GamepadAxis.LeftStickY);

            map.Register("MoveBackward", InputActionType.Held)
                .AddKey(KeyCode.S)
                .AddAxis(GamepadAxis.LeftStickY);

            map.Register("MoveLeft", InputActionType.Held)
                .AddKey(KeyCode.A)
                .AddAxis(GamepadAxis.LeftStickX);

            map.Register("MoveRight", InputActionType.Held)
                .AddKey(KeyCode.D)
                .AddAxis(GamepadAxis.LeftStickX);

            map.Register("Sprint", InputActionType.Held)
                .AddKey(KeyCode.LeftShift)
                .AddGamepad(GamepadButton.Y);

            map.Register("MoveUp", InputActionType.Held)
                .AddKey(KeyCode.Space)
                .AddGamepad(GamepadButton.RightBumper);

            map.Register("MoveDown", InputActionType.Held)
                .AddKey(KeyCode.LeftControl)
                .AddGamepad(GamepadButton.LeftBumper);

            // ════════════════════════════════════════════════════════════════════════════════
            map.Register("Jump", InputActionType.Pressed)
                .AddKey(KeyCode.Space);

            map.Register("Attack", InputActionType.Pressed)
                .AddMouse(MouseButton.Left);

            // ════════════════════════════════════════════════════════════════════════════════
            map.Register("MoveUpDouble", InputActionType.DoublePress)
                .AddKey(KeyCode.V);

            map.Register("MoveUpLong", InputActionType.LongPress)
                .AddKey(KeyCode.C);

            // ════════════════════════════════════════════════════════════════════════════════
            map.Register("ToggleCursorLock", InputActionType.Held)
                .AddKey(KeyCode.Escape);

            map.Register("Debug", InputActionType.Held)
                .AddKey(KeyCode.F3, KeyCode.G);

            // ════════════════════════════════════════════════════════════════════════════════
            // CONTEXT
            // ════════════════════════════════════════════════════════════════════════════════
            input.RegisterContext(
                InputContexts.Gameplay,
                "Gameplay",
                "Camera"
            );

            input.RegisterContext(
                InputContexts.Inventory,
                "Gameplay",
                "Inventory"
            );

            input.RegisterContext(
                InputContexts.Menu,
                "Menu"
            );

            input.EnableContext(InputContexts.Gameplay);

            // Example for Future Context Input Layer
            // input.DisableContext(InputContexts.Gameplay);
            // input.EnableContext(InputContexts.Menu);

            logger.Info(
                LogCategory,
                LogContext,
                "Initialized successfully"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize()
        {

        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRE-UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void PreTick(double preDeltaTime)
        {

        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FIXED-UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void FixedTick(double fixedDeltaTime)
        {

        }

        public void Tick(double deltaTime)
        {
            if (input.IsActionHeld(GameplayHandles.ToggleCursorLock))
                logger.Info(
                    LogCategory,
                    LogContext,
                    "Cursor Mode"
                );

            if (input.IsActionHeld(GameplayHandles.MoveForward))
                logger.Info(
                    LogCategory,
                    LogContext,
                    "GO"
                );

            if (input.IsActionHeld(GameplayHandles.MoveForward))
                logger.Info(
                    LogCategory,
                    LogContext,
                    "GO"
                );

            if (input.IsActionHeld(GameplayHandles.MoveBackward))
                logger.Info(
                    LogCategory,
                    LogContext,
                    "Back"
                );

            if (input.IsActionHeld(GameplayHandles.MoveLeft))
                logger.Info(
                    LogCategory,
                    LogContext,
                    "Left"
                );

            if (input.IsActionHeld(GameplayHandles.MoveRight))
                logger.Info(
                    LogCategory,
                    LogContext,
                    "Right"
                );

            if (input.IsActionPressed(GameplayHandles.Jump))
                logger.Info(
                    LogCategory,
                    LogContext,
                    "Jump"
                );

            if (input.IsActionPressed(GameplayHandles.Attack))
            {
                logger.Info(
                    LogCategory,
                    LogContext,
                    "Attack"
                );

                if (cursor is not null)
                {
                    if (cursor.GetCursorMode() == CursorMode.Locked)
                    {
                        cursor.SetCursorMode(CursorMode.Visible);
                        logger.Info(
                            LogCategory,
                            LogContext,
                            "Cursor NORMAL"
                        );
                    }
                    else
                    {
                        cursor.SetCursorMode(CursorMode.Locked);
                        logger.Info(
                            LogCategory,
                            LogContext,
                            "Cursor LOCKED"
                        );
                    }
                }
            }

            if (input.IsActionDoublePressed(GameplayHandles.MoveUpDouble))
                logger.Info(
                    LogCategory,
                    LogContext,
                    "DOUBLE JUMP"
                );

            if (input.IsActionLongPressed(GameplayHandles.MoveUpLong))
                logger.Info(
                    LogCategory,
                    LogContext,
                    "LONG JUMP"
                );

            if (input.IsActionHeld(GameplayHandles.Debug))
            {
                logger.Info(
                    LogCategory,
                    LogContext,
                    "F3"
                );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // POST-UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void PostTick(double postDeltaTime)
        { }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Render(FrameContext frameContext)
        { }
    }
}
