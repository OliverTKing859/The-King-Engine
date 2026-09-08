using CyA.Source.Module.Input.Context;
using CyA.Source.Module.Input.Handle;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Shader.Stage;
using TKingEngine.Assets;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Game.Application;
using TKingEngine.Internal.Core.Game.Services;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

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
    internal sealed class CyAGame :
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
        private ICursor  cursor = null!;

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

            logger = context.Logger;

            input  = context.Input;

            cursor = context.Cursor;

            // ════════════════════════════════════════════════════════════════════════
            // SHADER
            // ════════════════════════════════════════════════════════════════════════
            ShaderAsset vertShader = AssetLoader.LoadShader(
                typeof(CyAGame).Assembly,
                "CyA.assets.base.shaders.triangle.triangle.vert.spv",
                ShaderStage.Vertex
            );

            ShaderAsset fragShader = AssetLoader.LoadShader(
                typeof(CyAGame).Assembly,
                "CyA.assets.base.shaders.triangle.triangle.frag.spv",
                ShaderStage.Fragment
            );

            context.Graphics.SubmitShader(vertShader);
            context.Graphics.SubmitShader(fragShader);

            // ════════════════════════════════════════════════════════════════════════════════
            // GAMEPLAY MAP
            // ════════════════════════════════════════════════════════════════════════════════

            logger.Info(
                LogCategory.Game,
                LogContext,
                input.GetType().FullName ?? input.GetType().Name
            );

            input.Register.CreateMap("Gameplay", 50);

            input.Register.Action("Gameplay", "MoveForward", InputActionType.Held)
                .AddKey(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.W)
                .AddGamepad(GamepadButton.DPadUp)
                .AddAxis(GamepadAxis.LeftStickY);

            input.Register.Action("Gameplay", "MoveBackward", InputActionType.Held)
                .AddKey(KeyCode.S)
                .AddGamepad(GamepadButton.DPadDown)
                .AddAxis(GamepadAxis.LeftStickY);

            input.Register.Action("Gameplay", "MoveLeft", InputActionType.Held)
                .AddKey(KeyCode.A)
                .AddGamepad(GamepadButton.DPadLeft)
                .AddAxis(GamepadAxis.LeftStickX);

            input.Register.Action("Gameplay", "MoveRight", InputActionType.Held)
                .AddKey(KeyCode.D)
                .AddGamepad(GamepadButton.DPadRight)
                .AddAxis(GamepadAxis.LeftStickX);

            input.Register.Action("Gameplay", "Sprint", InputActionType.Held)
                .AddKey(KeyCode.LeftShift)
                .AddGamepad(GamepadButton.Y);

            input.Register.Action("Gameplay", "MoveUp", InputActionType.Held)
                .AddKey(KeyCode.Space)
                .AddGamepad(GamepadButton.RightBumper);

            input.Register.Action("Gameplay", "MoveDown", InputActionType.Held)
                .AddKey(KeyCode.LeftControl)
                .AddGamepad(GamepadButton.LeftBumper);

            // ════════════════════════════════════════════════════════════════════════════════
            input.Register.Action("Gameplay", "Jump", InputActionType.Pressed)
                .AddKey(KeyCode.Space)
                .AddGamepad(GamepadButton.LeftStick);

            input.Register.Action("Gameplay", "Attack", InputActionType.Pressed)
                .AddMouse(MouseButton.Left)
                .AddGamepad(GamepadButton.RightStick);

            // ════════════════════════════════════════════════════════════════════════════════
            input.Register.Action("Gameplay", "MoveUpDouble", InputActionType.DoublePress)
                .AddKey(KeyCode.V);

            input.Register.Action("Gameplay", "MoveUpLong", InputActionType.LongPress)
                .AddKey(KeyCode.C);

            // ════════════════════════════════════════════════════════════════════════════════
            input.Register.Action("Gameplay", "ToggleCursorLock", InputActionType.Held)
                .AddKey(KeyCode.Escape);

            input.Register.Action("Gameplay", "Debug", InputActionType.Held)
                .AddKey(KeyCode.F3, KeyCode.G);

            // ════════════════════════════════════════════════════════════════════════════════
            // CONTEXT
            // ════════════════════════════════════════════════════════════════════════════════
            input.RegisterMapSet(
                InputContexts.Gameplay,
                "Gameplay"
            );

            input.SetActionMapSet(InputContexts.Gameplay);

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
