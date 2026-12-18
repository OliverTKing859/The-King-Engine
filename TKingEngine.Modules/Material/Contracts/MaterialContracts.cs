using TKingEngine.API.Module.Material;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Material.Contracts;

[ModuleServiceContract("Material", "Composition")]
internal interface IMaterialServices
{
    IMaterial Material { get; }
}
