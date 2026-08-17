using TKingEngine.API.Module.Input.Action.Handle;

namespace TKingEngine.API.Module.Input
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
