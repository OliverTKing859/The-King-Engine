using TKingEngine.Internal.Composition.Module;

namespace TKingEngine.Composition.Registry.Module
{
    /// <summary>
    ///     🤝 Contract for the write-only module registryresponsible
    ///     for registering engine module instances during bootstrap composition.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the registration entry point used during engine startup to store module
    ///         instances. Registered modules are subsequently queried at runtime via
    ///         <see cref="Context.Modules.IModuleContext"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Context.Modules.IModuleContext"/>
    ///         <seealso cref="IModule"/>
    ///     </para>
    /// </remarks>
    public interface IModuleRegistry
    {
        /// <summary>
        ///     📜 Registers a module instance into the engine module registry.
        /// </summary>
        /// <typeparam name="TModule">The concrete module type implementing <see cref="IModule"/>.</typeparam>
        /// <param name="module">🧩 <i>The module instance to register.</i></param>
        void Register<TModule>(TModule module) where TModule : class, IModule;
    }
}
