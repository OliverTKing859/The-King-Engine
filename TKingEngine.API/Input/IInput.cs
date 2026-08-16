using TKingEngine.API.Input.Mouse;
using TKingEngine.API.Input.Query;

namespace TKingEngine.API.Input
{
    public interface IInput :
        IInputQuery,
        IInputMouseState,
        IInputScrollState
    {

    }
}
