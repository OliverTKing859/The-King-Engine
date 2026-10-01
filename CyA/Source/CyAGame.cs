using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Camera;
using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Action.Handle;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector2;
using TKingEngine.Mathematics.Albredo.Vector3;

using System.Runtime.InteropServices;

using CyA.Source.Module.Input.Context;
using CyA.Source.Module.Input.Handle;

using CyA.Source.Configuration;
using CyA.Source.Configuration.Settings;
using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

namespace CyA.Source
{
    /// <summary>
    ///     Public game implementation for "Create your Adventure".
    /// </summary>
    internal sealed class CyAGame : IGame, IGameConfigurable, IGameSettingsConsumer, IGameSettingsProvider
    {
        private const float MaxSpeed = 8f;
        private const float SprintMultiplier = 2.5f;
        private const float VerticalSpeed = 6f;
        private const float HorizontalAccelerationRate = 12f;
        private const float HorizontalDecelerationRate = 6f;
        private const float VerticalAccelerationRate = 20f;
        private const float VerticalDecelerationRate = 9f;
        private const float CameraLookSmoothing = 18f;

        private IGameContext game = null!;
        private Vec3F<float> velocity;
        private Vec2F<float> smoothedLookDelta;
        private bool cameraInputBlocked;
        private WindowMode? pendingWindowMode;
        private long diagnosticUpdateSequence;
        private CameraInputConfiguration cameraInputConfiguration = new();
        private CyAConfig configuration = CyAConfig.Defaults;
        private CyASettings settings = CyASettings.Defaults;
        // Previous RGB triangle reference path retained for regression testing.
        // private IMesh triangleMesh = null!;
        private IMesh cubeMesh = null!;
        // private IMaterial triangleMaterial = null!;
        private IMaterial cubeMaterial = null!;

        public void Initialize(IGameContext game)
        {
            ArgumentNullException.ThrowIfNull(game);

            this.game = game;

            if (game.Configuration.TryGet<IGameConfiguration>(
                    out IGameConfiguration? startupConfiguration))
            {
                configuration = CyAConfig.From(startupConfiguration!);
            }

            // Previous RGB triangle shader path retained for regression testing.
            // IShader vertexShader = game.Assets.Load<IShader>("shaders/triangle/triangle.vert");
            // game.Assets.Load<IShader>("shaders/triangle/triangle.frag");
            IShader textureShader = game.Assets.Load<IShader>("shaders/cube/cube.vert");
            game.Assets.Load<IShader>("shaders/cube/cube.frag");
            game.Assets.Load<IShader>("shaders/imgui/imgui.vert");
            game.Assets.Load<IShader>("shaders/imgui/imgui.frag");
            ITexture dirtTexture = game.Assets.Load<ITexture>("textures/blocks/dirt.png");

            cubeMesh = game.Mesh.Create(
                "TestCube",
                MemoryMarshal.AsBytes(CreateCubeVertices().AsSpan()).ToArray(),
                MemoryMarshal.AsBytes(CreateCubeIndices().AsSpan()).ToArray(),
                new MeshVertexElement("POSITION", 3, MeshVertexElementFormat.Float32, 0, 0),
                new MeshVertexElement("NORMAL", 3, MeshVertexElementFormat.Float32, 12, 1),
                new MeshVertexElement("UV", 2, MeshVertexElementFormat.Float32, 24, 2)
            );

            cubeMaterial = game.Material.Create("CubeDirt", textureShader);
            TextureFilter filter = TextureFilter.Nearest;
            cubeMaterial.SetTexture("Albedo", dirtTexture, filter);

            game.Input.Register.CreateMap("Gameplay", 50);

            game.Input.Register.Action("Gameplay", "MoveForward", InputActionType.Held)
                .AddKey(KeyCode.W)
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

            game.Input.Register.Action("Gameplay", "ToggleWindowMode", InputActionType.Pressed)
                .AddKey(KeyCode.F11);

            game.Input.RegisterMapSet(InputContexts.Gameplay, "Gameplay");
            game.Input.SetActionMapSet(InputContexts.Gameplay);
            game.Cursor.SetCursorMode(CursorMode.Locked);

            game.Logger.Info(
                LogCategory.Game,
                nameof(CyAGame),
                $"Initialized successfully (chunk distance: {configuration.World.ChunkDistance})"
            );
        }

        public void Configure(GameConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);
            cameraInputConfiguration = config.CameraInput;
        }

        public void ConfigureSettings(IGameConfiguration settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            this.settings = CyASettings.From(settings);
            cameraInputConfiguration = new CameraInputConfiguration
            {
                InvertX = this.settings.Camera.InvertX,
                InvertY = this.settings.Camera.InvertY
            };
        }

        public IGameConfiguration GetSettings()
        {
            if (settings.Camera.Sensitivity <= 0f)
                throw new InvalidOperationException(
                    "Camera sensitivity must be greater than zero before saving.");

            return settings;
        }

        public void Update()
        {
            long updateSequence = ++diagnosticUpdateSequence;
            Vec3F<float> cameraPositionBefore = game.Camera.Position;
            var cameraRotationBefore = game.Camera.Rotation;
            Vec2F<double> inputDeltaBefore = game.Input.MouseDelta;
            bool blockedBefore = cameraInputBlocked;
            if (game.Input.IsActionPressed(GameplayHandles.ToggleWindowMode))
            {
                WindowMode nextMode = game.Window.Mode switch
                {
                    WindowMode.Windowed => WindowMode.BorderlessWindowed,
                    WindowMode.BorderlessWindowed => WindowMode.Fullscreen,
                    WindowMode.Fullscreen => WindowMode.BorderlessFullscreen,
                    _ => WindowMode.Windowed
                };

                RuntimeSettingsChangeResult result = game.Settings.UpdateWindow(
                    new WindowSettingsChange { Mode = nextMode });
                if (result.Status is RuntimeSettingsChangeStatus.Applied
                    or RuntimeSettingsChangeStatus.Pending)
                {
                    pendingWindowMode = nextMode;
                    game.Input.MouseDeltaControl();
                }
                if (result.Status is not RuntimeSettingsChangeStatus.Applied
                    and not RuntimeSettingsChangeStatus.Pending
                    and not RuntimeSettingsChangeStatus.NoChange)
                {
                    game.Logger.Error(
                        LogCategory.Game,
                        nameof(CyAGame),
                        $"Could not apply window mode '{nextMode}'. "
                        + $"Status: {result.Status}. "
                        + $"Reason: {result.Message ?? "No reason was provided."}");
                }
            }

            UpdateCamera();

            if (updateSequence % 60 == 0)
            {
                game.Logger.Trace(LogCategory.Game, nameof(CyAGame),
                    $"DIAGNOSTIC CAMERA | UpdateSequence={updateSequence} | WindowMode={game.Window.Mode} | " +
                    $"WindowFocused={game.Window.IsFocused} | CameraPosition={game.Camera.Position} | " +
                    $"CameraRotation={game.Camera.Rotation} | Velocity={velocity} | " +
                    $"SmoothedLookDelta={smoothedLookDelta} | CameraInputBlocked={cameraInputBlocked} | " +
                    $"CameraInputBlockedChanged={blockedBefore != cameraInputBlocked} | " +
                    $"CameraStateChanged={!cameraPositionBefore.Equals(game.Camera.Position) || !cameraRotationBefore.Equals(game.Camera.Rotation)} | " +
                    $"InputSequence={game.Time.UpdateSequence} | InputMouseDelta={inputDeltaBefore} | " +
                    $"DeltaTime={game.Time.DeltaTime:F6} | FixedDeltaTime={game.Time.FixedDeltaTime:F6} | " +
                    $"TotalTime={game.Time.TotalTime:F6} | Thread={Environment.CurrentManagedThreadId}");
            }

            game.Renderer.Submit(
                cubeMesh,
                cubeMaterial,
                Mat4x4<float>.CreateTranslation(new Vec3F<float>(0f, 0f, -3f)));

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

        private void UpdateCamera()
        {
            if (pendingWindowMode is WindowMode pendingMode)
            {
                if (game.Window.Mode != pendingMode)
                {
                    velocity = Vec3F<float>.Zero;
                    smoothedLookDelta = Vec2F<float>.Zero;
                    game.Input.MouseDeltaControl();
                    cameraInputBlocked = true;
                    return;
                }

                pendingWindowMode = null;
                velocity = Vec3F<float>.Zero;
                smoothedLookDelta = Vec2F<float>.Zero;
                game.Input.MouseDeltaControl();
                cameraInputBlocked = false;
                return;
            }

            bool inputAllowed = game.Window.IsFocused
                              && game.Cursor.GetCursorMode() == CursorMode.Locked;
            if (!inputAllowed)
            {
                velocity = Vec3F<float>.Zero;
                smoothedLookDelta = Vec2F<float>.Zero;

                if (!cameraInputBlocked)
                {
                    game.Input.MouseDeltaControl();
                    cameraInputBlocked = true;
                }

                return;
            }

            if (cameraInputBlocked)
            {
                game.Input.MouseDeltaControl();
                cameraInputBlocked = false;
                return;
            }

            float forward = Axis(GameplayHandles.MoveForward, GameplayHandles.MoveBackward);
            float right = Axis(GameplayHandles.MoveRight, GameplayHandles.MoveLeft);
            float up = Axis(GameplayHandles.MoveUp, GameplayHandles.MoveDown);

            Vec3F<float> groundForward = ProjectToGround(
                game.Camera.Rotation.RotateVector(-Vec3F<float>.UnitZ));
            Vec3F<float> groundRight = ProjectToGround(
                game.Camera.Rotation.RotateVector(Vec3F<float>.UnitX));

            float horizontalLength = MathF.Sqrt(forward * forward + right * right);
            if (horizontalLength > 1f)
            {
                forward /= horizontalLength;
                right /= horizontalLength;
            }

            Vec3F<float> targetVelocity =
                (groundForward * forward + groundRight * right)
                * (game.Input.IsActionHeld(GameplayHandles.Sprint)
                    ? MaxSpeed * SprintMultiplier
                    : MaxSpeed)
                + Vec3F<float>.UnitY * (up * VerticalSpeed);

            float deltaTime = (float)Math.Max(0d, game.Time.DeltaTime);
            velocity = new Vec3F<float>(
                Approach(
                    velocity.X,
                    targetVelocity.X,
                    deltaTime,
                    HorizontalAccelerationRate,
                    HorizontalDecelerationRate),
                Approach(
                    velocity.Y,
                    targetVelocity.Y,
                    deltaTime,
                    VerticalAccelerationRate,
                    VerticalDecelerationRate),
                Approach(
                    velocity.Z,
                    targetVelocity.Z,
                    deltaTime,
                    HorizontalAccelerationRate,
                    HorizontalDecelerationRate));
            game.Camera.Move(velocity * deltaTime);

            float smoothing = 1f - MathF.Exp(-CameraLookSmoothing * deltaTime);
            float yawSign = cameraInputConfiguration.InvertX ? 1f : -1f;
            float pitchSign = cameraInputConfiguration.InvertY ? 1f : -1f;

            Vec2F<float> targetLookDelta = new(
                (float)game.Input.MouseDelta.X * settings.Camera.Sensitivity * yawSign,
                (float)game.Input.MouseDelta.Y * settings.Camera.Sensitivity * pitchSign);
            smoothedLookDelta = Vec2F<float>.Lerp(
                smoothedLookDelta,
                targetLookDelta,
                smoothing);

            game.Camera.RotateYaw(
                smoothedLookDelta.X);
            game.Camera.RotatePitch(
                smoothedLookDelta.Y);
        }

        private float Axis(InputActionHandle positive, InputActionHandle negative)
            => (game.Input.IsActionHeld(positive) ? 1f : 0f)
             - (game.Input.IsActionHeld(negative) ? 1f : 0f);

        private static float Approach(
            float current,
            float target,
            float deltaTime,
            float accelerationRate,
            float decelerationRate)
        {
            float rate = MathF.Abs(target) > 0.0001f
                ? accelerationRate
                : decelerationRate;
            float interpolation = 1f - MathF.Exp(-rate * deltaTime);
            return current + (target - current) * interpolation;
        }

        private static Vec3F<float> ProjectToGround(Vec3F<float> direction)
            => new Vec3F<float>(direction.X, 0f, direction.Z).Normalize();

        private static float[] CreateCubeVertices()
        {
            List<float> vertices = new(24 * 8);
            AddFace(vertices, new Vec3F<float>(0f, 0f, -1f),
                (-0.5f, -0.5f, -0.5f, 1f, 1f), (-0.5f, 0.5f, -0.5f, 1f, 0f),
                (0.5f, 0.5f, -0.5f, 0f, 0f), (0.5f, -0.5f, -0.5f, 0f, 1f));
            AddFace(vertices, new Vec3F<float>(0f, 0f, 1f),
                (-0.5f, -0.5f, 0.5f, 0f, 1f), (0.5f, -0.5f, 0.5f, 1f, 1f),
                (0.5f, 0.5f, 0.5f, 1f, 0f), (-0.5f, 0.5f, 0.5f, 0f, 0f));
            AddFace(vertices, new Vec3F<float>(-1f, 0f, 0f),
                (-0.5f, -0.5f, 0.5f, 1f, 1f), (-0.5f, 0.5f, 0.5f, 1f, 0f),
                (-0.5f, 0.5f, -0.5f, 0f, 0f), (-0.5f, -0.5f, -0.5f, 0f, 1f));
            AddFace(vertices, new Vec3F<float>(1f, 0f, 0f),
                (0.5f, -0.5f, -0.5f, 1f, 1f), (0.5f, 0.5f, -0.5f, 1f, 0f),
                (0.5f, 0.5f, 0.5f, 0f, 0f), (0.5f, -0.5f, 0.5f, 0f, 1f));
            // Top: V is explicitly oriented from north (-Z) to south (+Z).
            AddFace(vertices, new Vec3F<float>(0f, 1f, 0f),
                (-0.5f, 0.5f, -0.5f, 0f, 0f), (-0.5f, 0.5f, 0.5f, 0f, 1f),
                (0.5f, 0.5f, 0.5f, 1f, 1f), (0.5f, 0.5f, -0.5f, 1f, 0f));
            AddFace(vertices, new Vec3F<float>(0f, -1f, 0f),
                (-0.5f, -0.5f, 0.5f, 0f, 1f), (-0.5f, -0.5f, -0.5f, 0f, 0f),
                (0.5f, -0.5f, -0.5f, 1f, 0f), (0.5f, -0.5f, 0.5f, 1f, 1f));
            return vertices.ToArray();
        }

        private static uint[] CreateCubeIndices()
        {
            uint[] indices = new uint[36];
            for (uint face = 0; face < 6; face++)
            {
                uint offset = face * 4;
                int index = (int)(face * 6);
                indices[index++] = offset;
                indices[index++] = offset + 1;
                indices[index++] = offset + 2;
                indices[index++] = offset + 2;
                indices[index++] = offset + 3;
                indices[index] = offset;
            }
            return indices;
        }

        private static void AddFace(
            List<float> vertices,
            Vec3F<float> normal,
            (float X, float Y, float Z, float U, float V) a,
            (float X, float Y, float Z, float U, float V) b,
            (float X, float Y, float Z, float U, float V) c,
            (float X, float Y, float Z, float U, float V) d)
        {
            foreach (var vertex in new[] { a, b, c, d })
                vertices.AddRange([vertex.X, vertex.Y, vertex.Z, normal.X, normal.Y, normal.Z, vertex.U, vertex.V]);
        }

        public void FixedUpdate()
        { }
    }
}
