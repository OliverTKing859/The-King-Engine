using TKingEngine.API.Module.Assets;
using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Assets.Contracts;

[ModuleContractPolicy("Assets", "Renderer", "Composition")]
internal interface IAssetsContract
{
    IAssets Assets { get; }
    IAssetLoader Loader { get; }
}

[ModuleContractPolicy("Composition", "Assets", "Shader", "Texture")]
internal interface IAssetTypeContributor
{
    void RegisterAssetTypes(IAssetTypeRegistry registry);
}
