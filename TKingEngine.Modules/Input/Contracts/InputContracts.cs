using TKingEngine.API.Module.Input;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Modules.Input.Contracts;

[ModuleServiceContract("Input", "Cursor", "Composition")]
internal interface IInputPlatformServices
{
    IInput Input { get; }
    void ApplyPlatformInputEvent(PlatformInputEvent inputEvent);
    void PollPlatformDevices();
    void BindPlatformInputDispatcher(Func<PlatformInputEvent, bool> dispatcher);
}
