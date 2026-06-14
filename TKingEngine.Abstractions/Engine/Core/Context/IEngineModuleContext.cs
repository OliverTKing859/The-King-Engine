using TKingEngine.Abstractions.Engine.Core.Features;

namespace TKingEngine.Abstractions.Engine.Core.Context
{
    /// <summary>
    ///     Provides access to registered engine modules at runtime.
    /// </summary>
    public interface IEngineModuleContext
    {
        /// <summary>
        ///     Retrieves a registered module by type.
        /// </summary>
        /// <typeparam name="TModule">
        ///     Module type.
        /// </typeparam>
        /// <returns>
        ///     Registered module instance.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when module is not registered.
        /// </exception>
        TModule Get<TModule>() where TModule : class, IEngineFeatures;

        /// <summary>
        ///     Attempts to retrieve a module without throwing.
        /// </summary>
        /// <typeparam name="TModule">
        ///     Module type.
        /// </typeparam>
        /// <param name="module">
        ///     Resulting module instance if found.
        /// </param>
        /// <returns>
        ///     True if module exists; otherwise false.
        /// </returns>
        bool TryGet<TModule>(out TModule? module) where TModule : class, IEngineFeatures;

        /// <summary>
        ///     Checks whether a module is registered.
        /// </summary>
        /// <typeparam name="TModule">
        ///     Module type.
        /// </typeparam>
        /// <returns>
        ///     True if registered.
        /// </returns>
        bool Has<TModule>() where TModule : class, IEngineFeatures;
    }
}
