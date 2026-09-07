using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.Internal.Input.Sink.Mouse;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Input.State.Mouse
{
    /// <summary>
    ///     🧱 <b>Mouse input state</b> responsible for tracking cursor position,
    ///     per-frame movement and scroll deltas, and current and previous button states.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 The state stores the absolute cursor position together with
    ///         <b>frame-relative movement and scroll accumulators</b>.
    ///         Multiple mouse movement or scroll events received during the same
    ///         frame are accumulated into their respective deltas.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 <see cref="CommitFrame"/> transfers the current mouse button state
    ///         into the previous frame state and resets the per-frame movement and
    ///         scroll accumulators.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IMouseState"/>
    ///         <seealso cref="IMouseSink"/>
    ///     </para>
    /// </remarks>
    internal sealed class MouseState : IMouseSink, IMouseState
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger used for axis state diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category assigned to the input state.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying the axis state source.</i></summary>
        private static readonly string      LogContext  = nameof(MouseState);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public Vec2F<double> MousePosition { get; private set; }
        /// <inheritdoc />
        public Vec2F<double> MouseDelta { get; private set; }
        /// <inheritdoc />
        public Vec2F<double> ScrollDelta { get; private set; }

        /// <inheritdoc />
        public ulong CurrentMouseButtons { get; private set; }
        /// <inheritdoc />
        public ulong PreviousMouseButtons { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="MouseState"/> class.
        /// </summary>
        public MouseState(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "MouseState initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT (called by InputManager)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         Commits the current mouse button state as the previous frame state
        ///         and resets the current frame movement and scroll accumulators.
        ///     </para>
        ///
        ///     <para>
        ///         This operation establishes the temporal boundary between consecutive
        ///         input frames.
        ///     </para>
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
        /// <inheritdoc />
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
