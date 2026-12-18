using TKingEngine.API.Module.Assets;
using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Assets.Contracts;

[ModuleServiceContract("Assets", "Renderer", "Composition")]
internal interface IAssetsServices
{
    IAssets Assets { get; }
    IAssetLoader Loader { get; }
}

[ModuleServiceContract("Composition", "Assets", "Shader", "Texture")]
internal interface IAssetTypeContributor
{
    void RegisterAssetTypes(IAssetTypeRegistry registry);
}
