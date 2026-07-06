using System.Runtime.CompilerServices;
using TKingEngine.Abstractions.Core.Mathematics;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;
using TKingEngine.Abstractions.Module.Input.State;

namespace TKingEngine.Modules.Input.State
{
    /// <summary>
    ///     📦 Central frame-based input state container for keyboard, mouse,
    ///     and gamepad devices.
    ///     
    ///     <para>
    ///         Responsible for storing raw input snapshots and providing
    ///         high-performance query access for runtime systems.
    ///     </para>
    ///     
    ///     <para>
    ///         ⚙️ Designed for main-thread only execution inside the engine update loop.
    ///     </para>
    /// </summary>
    /// <remarks>
    ///     This class is frame-driven and must be updated via
    ///     <see cref="CommitFrame"/> and <see cref="EndFrame"/>.
    ///     
    ///     ⚠️ Input mutation must only occur on the engine main thread.
    /// </remarks>
    public sealed class InputState : 
        IInputSink
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly ILogger            logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "State";

        // ═══ ⚙️ Bit Size (internal engine logic)
        private const int BitSegmentSize = 64;

        // ════════════════════════════════════════════════════════════
        // KEYBOARD STATE TRACKING (128 BIT)
        // ════════════════════════════════════════════════════════════
        /// <summary>📦 Currently pressed keyboard keys (low 64-bit segment).</summary>
        internal ulong CurrentKeysLow;

        /// <summary>📦 Currently pressed keyboard keys (high 64-bit segment).</summary>
        internal ulong CurrentKeysHigh;

        /// <summary>📦 Previously pressed keyboard keys (low 64-bit segment).</summary>
        internal ulong PreviousKeysLow;

        /// <summary>📦 Previously pressed keyboard keys (high 64-bit segment).</summary>
        internal ulong PreviousKeysHigh;

        // ════════════════════════════════════════════════════════════
        // MOUSE STATE TRACKING
        // ════════════════════════════════════════════════════════════
        /// <summary>📦 Currently pressed mouse buttons.</summary>
        internal ulong CurrentMouseButtons;

        /// <summary>📦 Previously pressed mouse buttons.</summary>
        internal ulong PreviousMouseButtons;

        /// <summary>📦 Mouse cursor position.</summary>
        internal Vec2D<float> MousePosition;

        /// <summary>📦 Mouse movement delta per frame.</summary>
        internal Vec2D<float> MouseDelta;

        /// <summary>📦 Mouse wheel scroll delta.</summary>
        internal Vec2D<float> ScrollDelta;

        // ════════════════════════════════════════════════════════════
        /// <summary>???</summary>
        internal Vec2D<float> lastPosition;
        /// <summary>???</summary>
        internal bool         skipNextDelta;
        /// <summary>???</summary>
        internal bool         hasInitialPosition;

        // ════════════════════════════════════════════════════════════
        // GAMEPAD STATE TRACKING
        // ════════════════════════════════════════════════════════════
        /// <summary>📦 Currently pressed gamepad buttons.</summary>
        internal ulong CurrentGamepadButtons;

        /// <summary>📦 Previously pressed gamepad buttons.</summary>
        internal ulong PreviousGamepadButtons;

        /// <summary>
        /// 📦 Analog axis values (allocation-free fixed buffer).
        /// </summary>
        internal readonly float[] Axes =
            new float[Enum.GetValues<GamepadAxis>().Length];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Initializes a new instance of <see cref="InputState"/>.
        /// </summary>
        /// <param name="logger">🧠 Engine logger instance.</param>
        public InputState(
            ILogger logger
            )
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
        ///     🔄 Commits the current frame and snapshots previous input state.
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
            PreviousMouseButtons   = CurrentMouseButtons;

            // ═══ Gamepad
            PreviousGamepadButtons = CurrentGamepadButtons;

            // ═══ Reset per-frame accumulators
            MouseDelta  = Vec2D<float>.Zero;
            ScrollDelta = Vec2D<float>.Zero;
        }

        /// <summary>
        ///     🔄 Finalizes frame processing (post input pipeline step).
        ///     
        ///     <para>
        ///         This method is called at the end of each frame by the <see cref="InputManager"/>.
        ///     </para>
        /// </summary>
        internal void EndFrame()
        {
            // Reserved for future input post-processing pipeline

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
        public void OnKeyDown(
            KeyCode key
            )
        {
            int index = (int)key;
            ulong bit = Bit(
                index, out bool high
            );

            if (high)
                CurrentKeysHigh |= bit;
            else
                CurrentKeysLow |= bit;
        }

        /// <inheritdoc />
        public void OnKeyUp(
            KeyCode key
            )
        {
            int index = (int)key;
            ulong bit = Bit(
                index, out bool high
            );

            if (high)
                CurrentKeysHigh &= ~bit;
            else
                CurrentKeysLow &= ~bit;
        }

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – MOUSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonDown(
            MouseButton button
            )
            => CurrentMouseButtons
            |= 1UL << (int)button;

        /// <inheritdoc />
        public void OnMouseButtonUp(
            MouseButton button
            )
            => CurrentMouseButtons
            &= ~(1UL << (int)button
        );

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseMove(
            Vec2D<float> position,
            Vec2D<float> delta
            )
        {
            MousePosition = position;

            // ═══ Accumulate multiple mouse events within the same frame
            MouseDelta += delta;
        }

        /// <inheritdoc />
        public void OnScroll(Vec2D<float> delta)
            => ScrollDelta
            += delta;

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – GAMEPAD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonDown(
            GamepadButton button
            )
            => CurrentGamepadButtons 
            |= 1UL << (int)button;

        /// <inheritdoc />
        public void OnGamepadButtonUp(
            GamepadButton button
            )
            => CurrentGamepadButtons 
            &= ~(1UL << (int)button
        );

        /// <inheritdoc />
        public void OnGamepadAxis(
            GamepadAxis axis,
            float value
            )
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
        /// <summary>
        ///     ⚙️ Returns whether a key is currently pressed in the current frame state.
        /// </summary>
        /// <param name="index">Keyboard key index.</param>
        /// <returns>True if the key is currently pressed.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool GetCurrentKey(
            int index
            )
        {
            ulong bit = Bit(
                index, out bool high
            );

            return high
                ? (CurrentKeysHigh & bit) != 0
                : (CurrentKeysLow  & bit) != 0;
        }

        /// <summary>
        ///     ⚙️ Returns whether a key was pressed in the previous frame state.
        /// </summary>
        /// <param name="index">Keyboard key index.</param>
        /// <returns>True if the key was pressed in the previous frame.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool GetPreviousKey(
            int index
            )
        {
            ulong bit = Bit(
                index, out bool high
            );

            return high
                ? (PreviousKeysHigh & bit) != 0
                : (PreviousKeysLow  & bit) != 0;
        }

        // ════════════════════════════════════════════════════════════
        // HELPER BIT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Computes the bitmask and storage segment for a keyboard key index.
        /// </summary>
        private static ulong Bit(int index, out bool high)
        {
            high = index >= BitSegmentSize;
            return 1UL   << (index & 63);
        }
    }
}
