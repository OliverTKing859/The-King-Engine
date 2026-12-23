using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Window;

using TKingEngine.Modules.Cursor.State;

namespace TKingEngine.Modules.Cursor.Facade
{
    /// <summary>
    ///     🧰 High-level facade providing unified access to the cursor subsystem.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>CursorFacade</b> exposes the public <see cref="ICursor"/> contract
    ///         while delegating cursor state operations to the underlying <see cref="ICursorState"/>
    ///         implementation.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="ICursor"/>
    ///         <seealso cref="ICursorState"/>
    ///         <seealso cref="CursorMode"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorFacade : ICursorFacade, ICursor
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Internal cursor state provider used to execute cursor operations.</i></summary>
        private readonly ICursorState _state;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowId WindowId { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorFacade"/> class
        ///     with the specified cursor state provider.
        /// </summary>
        /// <param name="state">📦 <i>Internal cursor state provider used to execute cursor operations.</i></param>
        public CursorFacade(WindowId windowId, ICursorState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            this._state = state;
            WindowId    = windowId;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CURSOR MODE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Sets the active <see cref="CursorMode"/> through the underlying cursor state.
        /// </summary>
        /// <param name="mode">🖱️ <i>The cursor mode to apply.</i></param>
        public void SetCursorMode(CursorMode mode)
            => _state.SetCursorMode(mode);

        /// <summary>
        ///     🖱️ Returns the active <see cref="CursorMode"/> from the underlying cursor state.
        /// </summary>
        /// <returns>The active <see cref="CursorMode"/> value.</returns>
        public CursorMode GetCursorMode()
            => _state.GetCursorMode();
    }
}
