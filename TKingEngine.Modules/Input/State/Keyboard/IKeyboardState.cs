using TKingEngine.Internal.Input.Sink.Keyboard;

namespace TKingEngine.Modules.Input.State.Keyboard
{
    /// <summary>
    ///     🤝 <b>Keyboard input state contract</b> for tracking keyboard input
    ///     across the current and previous frames.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Defines the state operations required to query keyboard key states
    ///         and advance the temporal input state between frames.
    ///     </para>
    ///
    ///     <para>
    ///         ⌨️ Inherits keyboard input callbacks from <see cref="IKeyboardSink"/>,
    ///         allowing keyboard input events to update the associated state.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interface:</i>
    ///         <seealso cref="IKeyboardSink"/>
    ///     </para>
    /// </remarks>
    internal interface IKeyboardState : IKeyboardSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚙️ Determines whether a keyboard key is pressed in the current frame.</summary>
        /// <param name="index">🔢 <i>Integer index of the keyboard key.</i></param>
        /// <returns><i><b>True</b> if the key is currently pressed; otherwise, <b>false</b>.</i></returns>
        bool GetCurrentKey(int index);

        /// <summary>⚙️ Determines whether a keyboard key was pressed in the previous frame.</summary>
        /// <param name="index">🔢 <i>Integer index of the keyboard key.</i></param>
        /// <returns><i><b>True</b> if the key was pressed in the previous frame; otherwise, <b>false</b>.</i></returns>
        bool GetPreviousKey(int index);

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Commits the current keyboard state as the previous frame state.</summary>
        void CommitFrame();

        /// <summary>🔄 Finalizes processing for the current keyboard input frame.</summary>
        void EndFrame();
    }
}
