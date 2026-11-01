using System.Runtime.CompilerServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Keyboard;

using TKingEngine.Internal.Input.Sink.Keyboard;


namespace TKingEngine.Modules.Input.State.Keyboard
{
    /// <summary>
    ///     ⌨️ <b>Keyboard input state</b> responsible for tracking the current and previous
    ///     frame state of all supported keyboard keys.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 The state is represented by two 64-bit segments for both the current
    ///         and previous frame, allowing keyboard keys with indices from <b>0 to 127</b>
    ///         to be tracked through bitmasks.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 The current state is updated through <see cref="IKeyboardSink"/> callbacks,
    ///         while <see cref="CommitFrame"/> snapshots the active state into the previous
    ///         frame state for temporal input queries.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IKeyboardState"/>
    ///         <seealso cref="IKeyboardSink"/>
    ///     </para>
    /// </remarks>
    internal sealed class KeyboardState : IKeyboardState, IKeyboardSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger used for axis state diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category assigned to the input state.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying the axis state source.</i></summary>
        private static readonly string      LogContext  = nameof(KeyboardState);

        /// <summary>⚙️ <i>Number of bits contained in each keyboard state segment.</i></summary>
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
        ///     🐣 Initializes a new instance of the <see cref="KeyboardState"/> class.
        /// </summary>
        public KeyboardState(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "KeyboardState initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT (called by InputManager)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     This operation synchronizes the temporal keyboard state used to determine
        ///     changes between consecutive frames.
        /// </remarks>
        public void CommitFrame()
        {
            // ═══ Keyboard
            PreviousKeysLow  = CurrentKeysLow;
            PreviousKeysHigh = CurrentKeysHigh;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void EndFrame()
        {
            // Reserved for future input post-processing pipeline
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // KEYBOARD SINK
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyDown(KeyCode key)
        {
            int index = (int)key;

            ulong bit = Bit(index, out bool high);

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

            ulong bit = Bit(index, out bool high);

            if (high)
                CurrentKeysHigh &= ~bit;
            else
                CurrentKeysLow  &= ~bit;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL CHECK
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Determines whether the specified keyboard key is pressed in the current frame.
        /// </summary>
        /// <param name="index">🔢 <i>Integer index of the keyboard key.</i></param>
        /// <returns><i><b>True</b> if the key is currently pressed; otherwise, <b>false</b>.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool GetCurrentKey(int index)
        {
            ulong bit = Bit(index, out bool high);

            return high
                ? (CurrentKeysHigh & bit) != 0
                : (CurrentKeysLow  & bit) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Determines whether the specified keyboard key was pressed in the previous frame.
        /// </summary>
        /// <param name="index">🔢 <i>Integer index of the keyboard key.</i></param>
        /// <returns><i><b>True</b> if the key was pressed in the previous frame; otherwise, <b>false</b>.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool GetPreviousKey(int index)
        {
            ulong bit = Bit(index, out bool high);

            return high
                ? (PreviousKeysHigh & bit) != 0
                : (PreviousKeysLow  & bit) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER BIT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Calculates the bitmask and target 64-bit segment for a keyboard key index.
        /// </summary>
        /// <param name="index">🔢 <i>Integer index of the keyboard key.</i></param>
        /// <param name="high">🚩 <i>Indicates whether the key belongs to the high 64-bit segment.</i></param>
        /// <returns><i>The single-bit mask corresponding to the specified key index.</i></returns>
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
