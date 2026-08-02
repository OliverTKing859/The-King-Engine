using TKingEngine.Abstractions.Module.Cursor.API;
using TKingEngine.Abstractions.Module.Cursor.Modes;
using TKingEngine.Modules.Cursor.State;

namespace TKingEngine.Modules.Cursor.Facade
{
    /// <summary>
    ///     🧱 High-level unified implementation facade delegating public cursor controls to the internal cursor state handler.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>CursorFacade</b> acts as the entry point for downstream systems seeking to change or query cursor behavior through the engine cursor subsystem.
    ///         It hides complex state tracking, device resetting, and input delta suppression behind the public <see cref="ICursor"/> contract.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="ICursor"/>
    ///         <seealso cref="CursorState"/>
    ///         <seealso cref="CursorMode"/>
    ///     </para>
    /// </remarks>
    public sealed class CursorFacade : ICursor
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Internal state provider and backend command dispatcher.</i></summary>
        private readonly CursorState state;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorFacade"/> class wrapping the specified cursor state container.
        /// </summary>
        /// <param name="state">📦 <i>Internal state container and logic execution target.</i></param>
        public CursorFacade(CursorState state)
        {
            this.state = state;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SET CURSOR MODE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Delegates cursor mode updates and delta resets to the underlying state instance.
        /// </summary>
        /// <param name="mode">🖱️ <i>The desired cursor mode to apply.</i></param>
        public void SetCursorMode(CursorMode mode)
            => state.SetCursorMode(mode);

        // ════════════════════════════════════════════════════════════════════════════════
        // GET CURSOR MODE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖱️ Queries the underlying cursor state container for the active mode.
        /// </summary>
        /// <returns>The active <see cref="CursorMode"/> value.</returns>
        public CursorMode GetCursorMode()
            => state.GetCursorMode();
    }
}
