using TKingEngine.API.Input.Action.Handle;

namespace TKingEngine.API.Input.Query
{
    public interface IInputQuery
    {
        bool IsActionPressed(InputActionHandle handle);

        bool IsActionHeld(InputActionHandle handle);

        bool IsActionReleased(InputActionHandle handle);

        bool IsActionDoublePressed(InputActionHandle handle);

        bool IsActionLongPressed(InputActionHandle handle);
    }
}
