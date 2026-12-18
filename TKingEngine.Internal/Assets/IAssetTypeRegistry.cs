using TKingEngine.Internal.Composition;

namespace TKingEngine.Internal.Assets
{
    [ModuleContractPolicy("Assets", "Texture", "Shader")]
    internal interface IAssetTypeRegistry
    {
        void Register<T>(Func<string, T> loader) where T : class;
        T Load<T>(string path) where T : class;
    }
}
