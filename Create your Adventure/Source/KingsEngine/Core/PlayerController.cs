using Create_your_Adventure.Source.DevDebug;
using Create_your_Adventure.Source.KingsEngine.Core;
using Create_your_Adventure.Source.KingsEngine.Core.Events;
using Create_your_Adventure.Source.KingsEngine.Input;
using Silk.NET.Maths;

namespace Create_your_Adventure.Source.KingsEngine.Core
{
    /// <summary>
    /// Translates raw input into gameplay events via EventBus.
    /// Acts as the bridge between InputManager (raw device state) and
    /// game systems (Camera, Player, etc.) that react to input.
    /// Must tick BEFORE CameraManager in the update pipeline.
    /// </summary>
    public sealed class PlayerController : ITickable
    {
        // ══════════════════════════════════════════════════
        // DEPENDENCIES
        // ══════════════════════════════════════════════════
        private readonly InputManager inputManager;
        private readonly IEventBus eventBus;

        // ══════════════════════════════════════════════════
        // CONSTRUCTOR
        // ══════════════════════════════════════════════════
        public PlayerController(InputManager inputManager, IEventBus eventBus)
        {
            this.inputManager = inputManager;
            this.eventBus = eventBus;

            Logger.Info("[PLAYERCONTROLLER] Created");
        }

        // ══════════════════════════════════════════════════
        // TICK — reads actions, publishes events
        // ══════════════════════════════════════════════════
        public void Tick(double deltaTime)
        {
            // ═══ Build movement vector from registered actions (not hardcoded keys)
            float moveX = 0f, moveY = 0f, moveZ = 0f;

            if (inputManager.IsActionTriggered("MoveForward"))  moveZ += 1f;
            if (inputManager.IsActionTriggered("MoveBackward")) moveZ -= 1f;
            if (inputManager.IsActionTriggered("MoveLeft"))     moveX -= 1f;
            if (inputManager.IsActionTriggered("MoveRight"))    moveX += 1f;
            if (inputManager.IsActionTriggered("MoveUp"))       moveY += 1f;
            if (inputManager.IsActionTriggered("MoveDown"))     moveY -= 1f;

            bool sprint = inputManager.IsActionTriggered("Sprint");

            // ═══ Normalize diagonal movement
            var move = new Vector3D<float>(moveX, moveY, moveZ);
            if (move.LengthSquared > 1f)
                move = Vector3D.Normalize(move);

            // ═══ Publish movement event
            eventBus.Publish(new MoveInputEvent
            {
                Direction = move,
                IsSprinting = sprint
            });

            // ═══ Read raw look input (Mouse delta — no action needed, it's analog)
            var look = inputManager.GetLookVector();

            // ═══ Publish look event
            eventBus.Publish(new LookInputEvent
            {
                Delta = new Vector2D<float>(look.X, look.Y)
            });
        }
    }
}
