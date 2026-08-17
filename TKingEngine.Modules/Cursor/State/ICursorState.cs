using TKingEngine.API.Module.Cursor.Modes;

namespace TKingEngine.Modules.Cursor.State
{
    internal interface ICursorState
    {
        void SetCursorMode(CursorMode cursorMode);
        CursorMode GetCursorMode();

        void ApplyConfinement();
    }
}
