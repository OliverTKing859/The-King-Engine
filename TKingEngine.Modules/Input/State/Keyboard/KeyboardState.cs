using System.Runtime.CompilerServices;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.State.Keyboard;

namespace TKingEngine.Modules.Input.State.Keyboard
{
    internal sealed class KeyboardState : IKeyboardSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "KeyboardState";

        /// <summary>⚙️ <i>Bit length of single-segment ulong field.</i></summary>
        private const int BitSegmentSize = 64;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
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
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="KeyboardState"/> class using the specified logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used for diagnostics and runtime input warnings.</i></param>
        public KeyboardState(ILogger logger)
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
        // KEYBOARD SINK
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyDown(KeyCode key)
        {
            int index = (int)key;

            ulong bit = Bit(index,out bool high);

            if (high)
                CurrentKeysHigh |= bit;
            else
                CurrentKeysLow |= bit;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyUp(KeyCode key)
        {
            int index = (int)key;

            ulong bit = Bit(index,out bool high);

            if (high)
                CurrentKeysHigh &= ~bit;
            else
                CurrentKeysLow &= ~bit;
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
            ulong bit = Bit(index, out bool high);

            return high
                ? (CurrentKeysHigh & bit) != 0
                : (CurrentKeysLow & bit) != 0;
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
            ulong bit = Bit(index, out bool high);

            return high
                ? (PreviousKeysHigh & bit) != 0
                : (PreviousKeysLow & bit)  != 0;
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

            return 1UL << (index & 63);
        }
    }
}
