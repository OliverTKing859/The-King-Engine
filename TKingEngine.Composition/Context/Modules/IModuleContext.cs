using TKingEngine.Internal.Composition.Module;

namespace TKingEngine.Composition.Context.Modules
{
    /// <summary>
    ///     🤝 Contract for the read-only shared module context enabling type-based
    ///     resolution of registered engine modules at runtime.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Exposes methods for resolving and checking existing
    ///         <see cref="IModule"/> instances without exposing registration
    ///         or lifecycle management responsibilities.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IModule"/>
    ///     </para>
    /// </remarks>
    public interface IModuleContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Retrieves a registered engine module by its specific type.
        /// </summary>
        /// <typeparam name="TModule">The module type implementing <see cref="IModule"/>.</typeparam>

        TModule Get<TModule>() where TModule : class, IModule;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Attempts to retrieve a registered engine module by its type without throwing an exception.
        /// </summary>
        /// <typeparam name="TModule">The module type implementing <see cref="IModule"/>.</typeparam>
        /// <param name="module">🧩 <i>Output parameter containing the module instance if found; otherwise, <c>null</c>.</i></param>
        bool TryGet<TModule>(out TModule? module) where TModule : class, IModule;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Checks whether an engine module of the specified type is registered within the context.
        /// </summary>
        /// <typeparam name="TModule">The module type implementing <see cref="IModule"/>.</typeparam>
        bool Has<TModule>() where TModule : class, IModule;
    }
}
