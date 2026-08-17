namespace TKingEngine.API.Module.Input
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
