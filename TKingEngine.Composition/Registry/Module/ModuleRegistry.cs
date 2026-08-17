using TKingEngine.Composition.Context.Modules;
using TKingEngine.Internal.Composition.Module;

namespace TKingEngine.Composition.Registry.Module
{
    /// <summary>
    ///     🧱 Concrete write-only implementation of <see cref="IModuleRegistry"/> that stores
    ///     registered module instances within the shared <see cref="ModuleContext"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the primary registration gateway during engine bootstrap. Registration
    ///         order is determined externally by the engine bootstrap process. Module retrieval is intentionally segregated
    ///         and performed exclusively via <see cref="ModuleContext"/> and <see cref="IModuleContext"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IModuleRegistry"/>
    ///         <seealso cref="ModuleContext"/>
    ///         <seealso cref="IModuleContext"/>
    ///     </para>
    /// </remarks>
    public class ModuleRegistry : IModuleRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧩 <i>Shared module context instance receiving registered modules.</i></summary>
        private readonly ModuleContext moduleContext;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="ModuleRegistry"/> class
        ///     bound to the specified module context.
        /// </summary>
        /// <param name="moduleContext">🧩 <i>Shared module context that receives registered module instances.</i></param>
        public ModuleRegistry(ModuleContext moduleContext)
        {
            this.moduleContext = moduleContext;
        }
        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Register<TModule>(TModule module) where TModule : class, IModule
        {
            moduleContext.Modules[typeof(TModule)] = module;
        }
    }
}
