using TKingEngine.Composition.Lifecycle;

namespace TKingEngine.Composition.Registry.Module
{
    /// <summary>
    ///     Defines the registration contract for lifecycle-managed modules
    ///     during engine bootstrap.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The registry is responsible for storing module instances
    ///         so they can later be resolved through
    ///         <see cref="Context.IModuleContext"/>.
    ///     </para>
    ///     <para>
    ///         Registration typically occurs exclusively inside the
    ///         engine composition root during startup.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public interface IModuleRegistry
    {
        /// <summary>
        ///     Registers a module instance into the engine module registry.
        /// </summary>
        /// <typeparam name="TModule">
        ///     Concrete module type.
        /// </typeparam>
        /// <param name="module">
        ///     Module instance to register.
        /// </param>
        void Register<TModule>(TModule module)
            where TModule : class, IModule;
    }
}
