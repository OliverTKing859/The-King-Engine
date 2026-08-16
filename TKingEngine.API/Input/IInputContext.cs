using TKingEngine.API.Input.Context.Handle;

namespace TKingEngine.API.Input
{
    public interface IInputContext
    {
        void RegisterContext(InputContextHandle handle, params string[] mapNames);

        void SetContext(InputContextHandle handle);
    }
}
