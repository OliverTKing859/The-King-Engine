using Silk.NET.Maths;

namespace Create_your_Adventure.Source.KingsEngine.Core.Events
{
    // ══════════════════════════════════════════════════
    // INPUT EVENTS — Published by InputManager / PlayerController
    // ══════════════════════════════════════════════════

    /// <summary>
    /// Published when movement input is detected.
    /// Direction is normalized: X=strafe, Y=vertical, Z=forward/back.
    /// </summary>
    public readonly struct MoveInputEvent
    {
        public Vector3D<float> Direction { get; init; }
        public bool IsSprinting { get; init; }
    }

    /// <summary>
    /// Published when look/mouse input is detected.
    /// Delta contains raw mouse movement: X=yaw, Y=pitch.
    /// </summary>
    public readonly struct LookInputEvent
    {
        public Vector2D<float> Delta { get; init; }
    }

    // ══════════════════════════════════════════════════
    // WINDOW EVENTS — Published by WindowManager
    // ══════════════════════════════════════════════════

    /// <summary>
    /// Published when the window is resized.
    /// </summary>
    public readonly struct WindowResizeEvent
    {
        public int Width { get; init; }
        public int Height { get; init; }
    }
}
