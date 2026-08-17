using TKingEngine.API.Module.Input.Context.Handle;

namespace TKingEngine.API.Module.Input
{
    public interface IInputContext
    {
        void RegisterContext(InputContextHandle handle, params string[] mapNames);

        void SetContext(InputContextHandle handle);
    }
}
