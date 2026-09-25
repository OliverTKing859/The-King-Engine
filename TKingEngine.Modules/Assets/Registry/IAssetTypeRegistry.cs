using System;

namespace TKingEngine.Modules.Assets.Registry
{
    internal interface IAssetTypeRegistry
    {
        void Register<T>(Func<string, T> loader) where T : class;
        T Load<T>(string path) where T : class;
    }
}
