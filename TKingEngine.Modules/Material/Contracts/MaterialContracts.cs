using TKingEngine.API.Module.Material;

using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Material.Contracts;

[ModuleContractPolicy("Material", "Composition")]
public interface IMaterialContract
{
    IMaterial Material { get; }
}
