using System.Runtime.CompilerServices;

using TKingEngine.Abstractions.Engine.Module.Input.State;
using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Mouse;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Core.Math;

namespace TKingEngine.Modules.Input.State
{
    /// <summary>
    ///     Central runtime state container for all input sources (Keyboard, Mouse, Gamepad).
    ///     Part of the <see cref="TKingEngine.Modules.Input"/> layer and acts as a sink for
    ///     low-level input events defined in <see cref="TKingEngine.Abstractions.Input.Sink"/>.
    /// </summary>
    /// <remarks>
    ///     This class is frame-driven and must be updated via
    ///     <see cref="CommitFrame"/> and <see cref="EndFrame"/>.
    ///
    ///     It is designed for high-performance polling in a voxel-based real-time engine.
    ///
    ///     ⚠️ Main-thread only.
    ///     Input state mutation and polling must occur on the engine input/update thread.
    ///     Worker threads must not directly modify input state.
    /// </remarks>
    public sealed class InputState : IInputSink
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly ILogger            logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ Logging Context
        private static readonly string      LogContext  = "State";

        // ═══ Bit Size
        private const int BitSegmentSize = 64;

        // ════════════════════════════════════════════════════════════
        // KEYBOARD STATE TRACKING (128 BIT)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     The set of currently pressed keyboard keys.
        /// </summary>
        internal ulong CurrentKeysLow;

        /// <summary>
        ///     Upper 64-bit segment of the currently pressed keyboard key set.
        /// </summary>
        internal ulong CurrentKeysHigh;

        /// <summary>
        ///     The set of keyboard keys pressed in the previous frame.
        /// </summary>
        internal ulong PreviousKeysLow;

        /// <summary>
        ///     Upper 64-bit segment of the previous keyboard frame state.
        /// </summary>
        internal ulong PreviousKeysHigh;

        // ════════════════════════════════════════════════════════════
        // MOUSE STATE TRACKING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     The set of currently pressed mouse buttons.
        /// </summary>
        internal ulong CurrentMouseButtons;

        /// <summary>
        ///     The set of mouse buttons pressed in the previous frame.
        /// </summary>
        internal ulong PreviousMouseButtons;

        /// <summary>
        ///     The current position of the mouse cursor.
        /// </summary>
        internal Vec2D<float> MousePosition;

        /// <summary>
        ///     The delta movement of the mouse cursor since the last frame.
        /// </summary>
        internal Vec2D<float> MouseDelta;

        /// <summary>
        ///     The scroll delta value for the mouse wheel.
        /// </summary>
        internal float ScrollDelta;

        // ════════════════════════════════════════════════════════════
        // GAMEPAD STATE TRACKING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     The set of currently pressed gamepad buttons.
        /// </summary>
        internal ulong CurrentGamepadButtons;

        /// <summary>
        ///     The set of gamepad buttons pressed in the previous frame.
        /// </summary>
        internal ulong PreviousGamepadButtons;

        /// <summary>
        /// Fixed-size array for all GamepadAxis values.
        /// No Dictionary lookup = faster + allocation-free.
        /// </summary>
        internal readonly float[] Axes = new float[Enum.GetValues<GamepadAxis>().Length];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of <see cref="InputState"/>.
        /// </summary>
        /// <param name="logger">Engine logger instance for lifecycle and debugging output.</param>
        public InputState(ILogger logger)
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "InputState initialized"
            );
        }

        // ════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT (called by InputManager)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Prepares input state for a new frame by snapshotting previous input state.
        /// </summary>
        /// <remarks>
        ///     Called once per frame by the InputManager in the engine update loop.
        ///     Must not be called multiple times per frame.
        /// </remarks>
        internal void CommitFrame()
        {
            // ═══ Keyboard
            PreviousKeysLow  = CurrentKeysLow;
            PreviousKeysHigh = CurrentKeysHigh;

            // ═══ Mouse
            PreviousMouseButtons = CurrentMouseButtons;

            // ═══ Gamepad
            PreviousGamepadButtons = CurrentGamepadButtons;

            // ═══ Reset per-frame accumulators
            MouseDelta = Vec2D<float>.Zero;
            ScrollDelta = 0f;
        }

        /// <summary>
        ///     Finalizes the frame processing.
        ///         <para>
        ///         This method is called at the end of each frame by the <see cref="InputManager"/>.
        ///         </para>
        /// </summary>
        internal void EndFrame()
        {
            // Currently reserved for future pipeline hooks (input filtering, smoothing, etc.)
            // For mouse smoothing – relevant later

            // Future:
            // - Mouse smoothing!!!
            // - Input filtering
            // - Raw input post-processing
            // - Gesture cleanup
            // - Temporal buffering
        }

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – KEYBOARD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyDown(KeyCode key)
        {
            int index = (int)key;
            ulong bit = Bit(index, out bool high);

            if (high)
                CurrentKeysHigh |= bit;
            else
                CurrentKeysLow |= bit;
        }

        /// <inheritdoc />
        public void OnKeyUp(KeyCode key)
        {
            int index = (int)key;
            ulong bit = Bit(index, out bool high);

            if (high)
                CurrentKeysHigh &= ~bit;
            else
                CurrentKeysLow &= ~bit;
        }

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – MOUSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonDown(MouseButton button)
            => CurrentMouseButtons |= 1UL << (int)button;

        /// <inheritdoc />
        public void OnMouseButtonUp(MouseButton button)
            => CurrentMouseButtons &= ~(1UL << (int)button);

        /// <inheritdoc />
        public void OnMouseMove(Vec2D<float> position, Vec2D<float> delta)
        {
            MousePosition = position;

            // ═══ Accumulate multiple mouse events within the same frame
            MouseDelta = MouseDelta + delta;
        }

        /// <inheritdoc />
        public void OnScroll(float delta) => ScrollDelta += delta;

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – GAMEPAD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonDown(GamepadButton button)
            => CurrentGamepadButtons |= 1UL << (int)button;

        /// <inheritdoc />
        public void OnGamepadButtonUp(GamepadButton button)
            => CurrentGamepadButtons &= ~(1UL << (int)button);

        /// <inheritdoc />
        public void OnGamepadAxis(GamepadAxis axis, float value)
        {
            int index = (int)axis;

            if ((uint)index >= (uint)Axes.Length)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Invalid gamepad axis index: {index}"
                );

                return; // ═══ safety guard against invalid enum values
            }

            Axes[index] = value;

        }

        // ════════════════════════════════════════════════════════════
        // INTERNAL CHECK
        // ════════════════════════════════════════════════════════════
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool GetCurrentKey(int index)
        {
            ulong bit = Bit(index, out bool high);

            return high
                ? (CurrentKeysHigh & bit) != 0
                : (CurrentKeysLow  & bit) != 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool GetPreviousKey(int index)
        {
            ulong bit = Bit(index, out bool high);

            return high
                ? (PreviousKeysHigh & bit) != 0
                : (PreviousKeysLow  & bit) != 0;
        }

        // ════════════════════════════════════════════════════════════
        // HELPER BIT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Computes the bitmask and storage segment for a keyboard key index.
        /// </summary>
        private static ulong Bit(int index, out bool high)
        {
            high = index >= BitSegmentSize;
            return 1UL << (index & 63);
        }
    }
}
