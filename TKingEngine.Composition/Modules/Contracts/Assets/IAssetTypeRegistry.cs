using System;

namespace TKingEngine.Composition.Modules.Contracts.Assets
{
    internal interface IAssetTypeRegistry
    {
        void Register<T>(Func<string, T> loader) where T : class;
        T Load<T>(string path) where T : class;
    }
}
