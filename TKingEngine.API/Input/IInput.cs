namespace TKingEngine.API.Input
{
    public interface IInput :
        IInputQuery,
        IInputContext,
        IInputMouseState,
        IMouseDeltaControl,
        IInputScrollState
    {
        IInputRegisterMap Register { get; }
    }
}
