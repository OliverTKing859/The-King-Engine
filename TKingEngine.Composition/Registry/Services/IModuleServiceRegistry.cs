namespace TKingEngine.Composition.Registry.Services
{
    /// <summary>
    ///     Registers service submodules into the engine's service container.
    ///     Used during composition, before any module is activated.
    /// </summary>
    public interface IModuleServiceRegistry
    {
        void Register<TService>(TService instance)
            where TService : class;
    }
}
