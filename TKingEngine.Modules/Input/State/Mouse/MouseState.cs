using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.Internal.Input.Sink.Mouse;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Input.State.Mouse
{
    internal sealed class MouseState : IMouseSink, IMouseState
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Absolute mouse cursor position in display coordinates.</summary>
        public Vec2F<double> MousePosition { get; private set; }

        /// <summary>📦 Accumulated mouse movement offset delta across current frame.</summary>
        public Vec2F<double> MouseDelta { get; private set; }
        /// <summary>📦 Accumulated mouse scroll delta across current frame.</summary>
        public Vec2F<double> ScrollDelta { get; private set; }

        /// <summary>📦 Currently pressed mouse button bitfield mask.</summary>
        public ulong CurrentMouseButtons { get; private set; }
        /// <summary>📦 Previously pressed mouse button bitfield mask from former frame.</summary>
        public ulong PreviousMouseButtons { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="MouseState"/> class using the specified logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used for diagnostics and runtime input warnings.</i></param>
        public MouseState() { }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT (called by InputManager)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Snapshots current frame input state into previous frame history buffers and clears relative frame deltas.
        /// </summary>
        /// <remarks>
        ///     Must be called once per frame by the owning input lifecycle manager
        ///     to synchronize previous and current input states.
        /// </remarks>
        public void CommitFrame()
        {
            // ═══ Mouse
            PreviousMouseButtons = CurrentMouseButtons;

            // ═══ Reset per-frame accumulators
            MouseDelta  = Vec2F<double>.Zero;
            ScrollDelta = Vec2F<double>.Zero;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Performs post-processing cleanup and finalization logic at the termination of the current frame update.
        /// </summary>
        public void EndFrame()
        {
            // Reserved for future input post-processing pipeline

            // Future:
            // - Mouse smoothing!!!
            // - Input filtering
            // - Raw input post-processing
            // - Gesture cleanup
            // - Temporal buffering
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MOUSE SINK
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonDown(MouseButton button)
            => CurrentMouseButtons |= 1UL << (int)button;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonUp(MouseButton button)
            => CurrentMouseButtons &= ~(1UL << (int)button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseMove(
            Vec2F<double> position,
            Vec2F<double> delta
            )
        {
            MousePosition = position;

            // ═══ Accumulate multiple mouse events within the same frame
            MouseDelta   += delta;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void MouseResetDelta()
            => MouseDelta = Vec2F<double>.Zero;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnScroll(Vec2F<double> delta)
            => ScrollDelta += delta;
    }
}
