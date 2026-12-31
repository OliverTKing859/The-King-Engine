using TKingEngine.API.Module.Assets;

using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Assets.Contracts;

[ModuleContractPolicy("Assets", "Renderer", "Composition")]
public interface IAssetsContract
{
    IAssets Assets { get; }
    IAssetLoader Loader { get; }
}

[ModuleContractPolicy("Composition", "Assets", "Shader", "Texture")]
public interface IAssetTypeContributor
{
    void RegisterAssetTypes(IAssetTypeRegistry registry);
}
