using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Shader;

using System.Runtime.InteropServices;

using CyA.Source.Module.Input.Context;
using CyA.Source.Module.Input.Handle;

namespace CyA.Source
{
    /// <summary>
    ///     Public game implementation for "Create your Adventure".
    /// </summary>
    internal sealed class CyAGame : IGame
    {
        private IGameContext game = null!;
        private IMesh triangleMesh = null!;
        private IMaterial triangleMaterial = null!;

        public void Initialize(IGameContext game)
        {
            ArgumentNullException.ThrowIfNull(game);

            this.game = game;

            IShader vertexShader = game.Assets.Load<IShader>("shaders/triangle/triangle.vert");
            game.Assets.Load<IShader>("shaders/triangle/triangle.frag");

            float[] triangleVertices =
            [
                 0.0f,  0.6f, 1.0f, 0.0f, 0.0f,
                -0.6f, -0.6f, 0.0f, 1.0f, 0.0f,
                 0.6f, -0.6f, 0.0f, 0.0f, 1.0f
            ];

            triangleMesh = game.Mesh.Create(
                "PublicApiTriangle",
                MemoryMarshal.AsBytes(triangleVertices.AsSpan()).ToArray(),
                ReadOnlyMemory<byte>.Empty
            );

            triangleMaterial = game.Material.Create(
                "PublicApiTriangleMaterial",
                vertexShader
            );

            game.Input.Register.CreateMap("Gameplay", 50);

            game.Input.Register.Action("Gameplay", "MoveForward", InputActionType.Held)
                .AddKey(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.W)
                .AddGamepad(GamepadButton.DPadUp)
                .AddAxis(GamepadAxis.LeftStickY);

            game.Input.Register.Action("Gameplay", "MoveBackward", InputActionType.Held)
                .AddKey(KeyCode.S)
                .AddGamepad(GamepadButton.DPadDown)
                .AddAxis(GamepadAxis.LeftStickY);

            game.Input.Register.Action("Gameplay", "MoveLeft", InputActionType.Held)
                .AddKey(KeyCode.A)
                .AddGamepad(GamepadButton.DPadLeft)
                .AddAxis(GamepadAxis.LeftStickX);

            game.Input.Register.Action("Gameplay", "MoveRight", InputActionType.Held)
                .AddKey(KeyCode.D)
                .AddGamepad(GamepadButton.DPadRight)
                .AddAxis(GamepadAxis.LeftStickX);

            game.Input.Register.Action("Gameplay", "Sprint", InputActionType.Held)
                .AddKey(KeyCode.LeftShift)
                .AddGamepad(GamepadButton.Y);

            game.Input.Register.Action("Gameplay", "MoveUp", InputActionType.Held)
                .AddKey(KeyCode.Space)
                .AddGamepad(GamepadButton.RightBumper);

            game.Input.Register.Action("Gameplay", "MoveDown", InputActionType.Held)
                .AddKey(KeyCode.LeftControl)
                .AddGamepad(GamepadButton.LeftBumper);

            game.Input.Register.Action("Gameplay", "Jump", InputActionType.Pressed)
                .AddKey(KeyCode.Space)
                .AddGamepad(GamepadButton.LeftStick);

            game.Input.Register.Action("Gameplay", "Attack", InputActionType.Pressed)
                .AddMouse(MouseButton.Left)
                .AddGamepad(GamepadButton.RightStick);

            game.Input.Register.Action("Gameplay", "MoveUpDouble", InputActionType.DoublePress)
                .AddKey(KeyCode.V);

            game.Input.Register.Action("Gameplay", "MoveUpLong", InputActionType.LongPress)
                .AddKey(KeyCode.C);

            game.Input.Register.Action("Gameplay", "ToggleCursorLock", InputActionType.Held)
                .AddKey(KeyCode.Escape);

            game.Input.Register.Action("Gameplay", "Debug", InputActionType.Held)
                .AddKey(KeyCode.F3, KeyCode.G);

            game.Input.RegisterMapSet(InputContexts.Gameplay, "Gameplay");
            game.Input.SetActionMapSet(InputContexts.Gameplay);

            game.Logger.Info(
                LogCategory.Game,
                nameof(CyAGame),
                "Initialized successfully"
            );
        }

        public void Update()
        {
            game.Renderer.Submit(triangleMesh, triangleMaterial);

            if (game.Input.IsActionHeld(GameplayHandles.MoveForward))
                game.Logger.Info(LogCategory.Game, nameof(CyAGame), "GO");

            if (game.Input.IsActionHeld(GameplayHandles.MoveBackward))
                game.Logger.Info(LogCategory.Game, nameof(CyAGame), "Back");

            if (game.Input.IsActionHeld(GameplayHandles.MoveLeft))
                game.Logger.Info(LogCategory.Game, nameof(CyAGame), "Left");

            if (game.Input.IsActionHeld(GameplayHandles.MoveRight))
                game.Logger.Info(LogCategory.Game, nameof(CyAGame), "Right");

            if (game.Input.IsActionPressed(GameplayHandles.Jump))
                game.Logger.Info(LogCategory.Game, nameof(CyAGame), "Jump");

            if (game.Input.IsActionPressed(GameplayHandles.Attack))
            {
                game.Logger.Info(LogCategory.Game, nameof(CyAGame), "Attack");

                if (game.Cursor.GetCursorMode() == CursorMode.Locked)
                {
                    game.Cursor.SetCursorMode(CursorMode.Visible);
                    game.Logger.Info(LogCategory.Game, nameof(CyAGame), "Cursor NORMAL");
                }
                else
                {
                    game.Cursor.SetCursorMode(CursorMode.Locked);
                    game.Logger.Info(LogCategory.Game, nameof(CyAGame), "Cursor LOCKED");
                }
            }

            if (game.Input.IsActionDoublePressed(GameplayHandles.MoveUpDouble))
                game.Logger.Info(LogCategory.Game, nameof(CyAGame), "DOUBLE JUMP");

            if (game.Input.IsActionLongPressed(GameplayHandles.MoveUpLong))
                game.Logger.Info(LogCategory.Game, nameof(CyAGame), "LONG JUMP");

            if (game.Input.IsActionHeld(GameplayHandles.Debug))
                game.Logger.Info(LogCategory.Game, nameof(CyAGame), "F3");
        }

        public void FixedUpdate()
        { }
    }
}
