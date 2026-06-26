namespace TKingEngine.Composition.Services
{
    /// <summary>
    ///     Provides access to registered service submodules at runtime.
    ///     Mirrors <see cref="Context.IModuleContext"/>, but for
    ///     Infrastructure-level submodules instead of engine modules.
    /// </summary>
    public interface IModuleServices
    {
        TService Get<TService>()
            where TService : class;

        bool TryGet<TService>(out TService? service)
            where TService : class;

        bool Has<TService>()
            where TService : class;
    }
}
