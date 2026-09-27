using TKingEngine.API.Module.Cursor.Modes;

namespace TKingEngine.Modules.Cursor.State
{
    /// <summary>
    ///     🤝 Defines the internal state contract for tracking and applying the active <see cref="CursorMode"/>.
    /// </summary>
    internal interface ICursorState
    {
        /// <summary>
        ///     ⚙️ Sets the active <see cref="CursorMode"/>.
        /// </summary>
        /// <param name="cursorMode">🖱️ <i>The cursor mode to set as active.</i></param>
        void SetCursorMode(CursorMode cursorMode);

        /// <summary>
        ///     🖱️ Gets the currently active <see cref="CursorMode"/>.
        /// </summary>
        /// <returns>The currently active <see cref="CursorMode"/>.</returns>
        CursorMode GetCursorMode();
        
        /// <summary>
        ///     🗺️ Applies cursor confinement according to the active <see cref="CursorMode"/>.
        /// </summary>
        void ApplyConfinement();

        void ApplyPlatformMode(CursorMode cursorMode);

        void ApplyPlatformPosition(TKingEngine.Mathematics.Albredo.Vector2.Vec2F<double> position);
    }
}
