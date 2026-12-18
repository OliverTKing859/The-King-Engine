using TKingEngine.API.Module.Camera;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Camera.Contracts;

[ModuleServiceContract("Camera", "Composition")]
internal interface ICameraServices
{
    ICamera Camera { get; }
}
