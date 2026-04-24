namespace TKingEngine.Abstractions.Input
{
    public interface IInput
    {
        bool IsActionPressed(string name);
        bool IsActionHeld(string name);
        bool IsActionReleased(string name);
    }
}
