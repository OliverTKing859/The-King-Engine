using TKingEngine.Internal.Assets;

namespace TKingEngine.Modules.Assets.Registry
{
    /// <summary>
    ///     Maps public asset contracts to their dedicated loaders.
    /// </summary>
    internal sealed class AssetTypeRegistry : IAssetTypeRegistry
    {
        private readonly Dictionary<Type, Func<string, object>> _loaders = new();

        public void Register<T>(Func<string, T> loader) where T : class
        {
            ArgumentNullException.ThrowIfNull(loader);

            _loaders[typeof(T)] = path => loader(path);
        }

        public T Load<T>(string path) where T : class
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);

            if (_loaders.TryGetValue(typeof(T), out Func<string, object>? loader))
                return (T)loader(path);

            throw new NotSupportedException(
                $"Assets of type '{typeof(T).FullName}' are not supported by the current asset pipeline."
                );
        }
    }
}
