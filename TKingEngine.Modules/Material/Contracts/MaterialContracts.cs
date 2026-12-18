using TKingEngine.API.Module.Material;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Material.Contracts;

[ModuleContractPolicy("Material", "Composition")]
internal interface IMaterialContract
{
    IMaterial Material { get; }
}
