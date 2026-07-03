using TKingEngine.Abstractions.Module.Cursor.API;
using TKingEngine.Abstractions.Module.Cursor.Modes;
using TKingEngine.Modules.Cursor.State;

namespace TKingEngine.Modules.Cursor.Facade
{
    public sealed class CursorFacade :
        ICursor
    {
        private CursorState state;

        public CursorFacade(CursorState state)
        {
            this.state = state;
        }

        public void SetCursorMode(CursorMode mode)
            => state.SetCursorMode(mode);
        public CursorMode GetCursorMode()
            => state.GetCursorMode();
    }
}
