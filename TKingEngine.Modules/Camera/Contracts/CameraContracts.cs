using TKingEngine.API.Module.Camera;

using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Camera.Contracts;

[ModuleContractPolicy("Camera", "Composition")]
public interface ICameraContract
{
    ICamera Camera { get; }
}
