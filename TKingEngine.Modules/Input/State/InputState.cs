using System.Runtime.CompilerServices;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;
using TKingEngine.Abstractions.Module.Input.State;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Input.State
{
    /// <summary>
    ///     📦 <b>Frame-based input state container</b> storing processed device input states
    ///     received through <see cref="IInputSink"/> and providing high-performance queries
    ///     for keyboard, mouse, and gamepad states.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Stores high-frequency input events emitted during frame execution and provides deterministic state switching between frame ticks.
    ///         Keyboard keys are represented in a 128-bit bitmask layout using two 64-bit segments to prevent heap allocations.
    ///     </para>
    ///
    ///     <para>
    ///         The lifecycle execution per frame consists of:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref = "CommitFrame" /></ term >
    ///                 < description >
    ///                     🔄 Copies current button states into previous frame history
    ///                     and resets per - frame accumulated values.
    ///                 </description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref = "EndFrame" /></ term >
    ///                 < description >
    ///                     🔄 Reserved lifecycle callback for future input post-processing.
    ///                 </description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputSink"/>
    ///         <seealso cref="KeyCode"/>
    ///         <seealso cref="MouseButton"/>
    ///         <seealso cref="GamepadButton"/>
    ///         <seealso cref="GamepadAxis"/>
    ///     </para>
    /// </remarks>
    public sealed class InputState : IInputSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "State";

        /// <summary>⚙️ <i>Bit length of single-segment ulong field.</i></summary>
        private const int BitSegmentSize = 64;

        // ════════════════════════════════════════════════════════════════════════════════
        // KEYBOARD STATE TRACKING (128 BIT)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Currently pressed keyboard keys bitmask (indices 0 to 63).</summary>
        internal ulong CurrentKeysLow;
        /// <summary>📦 Currently pressed keyboard keys bitmask (indices 64 to 127).</summary>
        internal ulong CurrentKeysHigh;

        /// <summary>📦 Previously pressed keyboard keys bitmask from former frame (indices 0 to 63).</summary>
        internal ulong PreviousKeysLow;
        /// <summary>📦 Previously pressed keyboard keys bitmask from former frame (indices 64 to 127).</summary>
        internal ulong PreviousKeysHigh;

        // ════════════════════════════════════════════════════════════════════════════════
        // MOUSE STATE TRACKING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Currently pressed mouse button bitfield mask.</summary>
        internal ulong CurrentMouseButtons;
        /// <summary>📦 Previously pressed mouse button bitfield mask from former frame.</summary>
        internal ulong PreviousMouseButtons;

        /// <summary>📦 Absolute mouse cursor position in display coordinates.</summary>
        internal Vec2F<double> MousePosition;

        /// <summary>📦 Accumulated mouse movement offset delta across current frame.</summary>
        internal Vec2F<double> MouseDelta;
        /// <summary>📦 Accumulated mouse scroll delta across current frame.</summary>
        internal Vec2F<double> ScrollDelta;

        // ════════════════════════════════════════════════════════════════════════════════
        // GAMEPAD STATE TRACKING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Currently pressed gamepad button bitfield mask.</summary>
        internal ulong CurrentGamepadButtons;
        /// <summary>📦 Previously pressed gamepad button bitfield mask from former frame.</summary>
        internal ulong PreviousGamepadButtons;

        /// <summary>
        ///     📦 Fixed-size array storing current analog gamepad axis positions.
        ///     The array is allocated once during initialization and reused afterwards.
        /// </summary>
        internal readonly float[] Axes = new float[Enum.GetValues<GamepadAxis>().Length];

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputState"/> class using the specified logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used for diagnostics and runtime input warnings.</i></param>
        public InputState(ILogger logger)
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "InputState initialized"
            );
        }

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
            MouseDelta  = Vec2F<double>.Zero;
            ScrollDelta = Vec2F<double>.Zero;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Performs post-processing cleanup and finalization logic at the termination of the current frame update.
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

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – KEYBOARD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyDown(KeyCode key)
        {
            int index = (int)key;

            ulong bit = Bit(
                         index,
                out bool high
            );

            if (high)
                CurrentKeysHigh |= bit;
            else
                CurrentKeysLow  |= bit;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyUp(KeyCode key)
        {
            int index = (int)key;

            ulong bit = Bit(
                         index,
                out bool high
            );

            if (high)
                CurrentKeysHigh &= ~bit;
            else
                CurrentKeysLow  &= ~bit;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – MOUSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonDown(MouseButton button)
            => CurrentMouseButtons
            |= 1UL << (int)button;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonUp(MouseButton button)
            => CurrentMouseButtons
            &= ~(1UL << (int)button
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseMove(
            Vec2F<double> position,
            Vec2F<double> delta
            )
        {
            MousePosition = position;

            // ═══ Accumulate multiple mouse events within the same frame
            MouseDelta += delta;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnScroll(Vec2F<double> delta)
            => ScrollDelta
            += delta;

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – GAMEPAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonDown(GamepadButton button)
            => CurrentGamepadButtons 
            |= 1UL << (int)button;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonUp(GamepadButton button)
            => CurrentGamepadButtons 
            &= ~(1UL << (int)button
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadAxis(
            GamepadAxis axis,
            float       value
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

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL CHECK
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Evaluates whether a specific keyboard key index is currently pressed in the active frame state.
        /// </summary>
        /// <param name="index">🔢 <i>The integer index representation of the keyboard key.</i></param>
        /// <returns>True if the key is pressed in the active frame; otherwise, false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool GetCurrentKey(int index)
        {
            ulong bit = Bit(
                         index,
                out bool high
            );

            return high
                ? (CurrentKeysHigh & bit) != 0
                : (CurrentKeysLow  & bit) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Evaluates whether a specific keyboard key index was pressed during the previous frame state.
        /// </summary>
        /// <param name="index">🔢 <i>The integer index representation of the keyboard key.</i></param>
        /// <returns>True if the key was pressed in the preceding frame; otherwise, false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool GetPreviousKey(int index)
        {
            ulong bit = Bit(
                         index,
                out bool high
            );

            return high
                ? (PreviousKeysHigh & bit) != 0
                : (PreviousKeysLow  & bit) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER BIT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Calculates the target segment flag and single bitmask for a given keyboard key index.
        /// </summary>
        /// <param name="index">🔢 <i>The target key index.</i></param>
        /// <param name="high">🚩 <i>Out parameter set to true if the bit resides in the high 64-bit segment.</i></param>
        /// <returns>The calculated 64-bit single-bit mask.</returns>
        private static ulong Bit(
            int      index,
            out bool high
            )
        {
            high = index >= BitSegmentSize;
            return 1UL   << (index & 63);
        }
    }
}
