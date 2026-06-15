using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Registry;

namespace TKingEngine.Core.Engine.Module.Context
{
    /// <summary>
    ///     Default implementation of <see cref="IModuleRegistry"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Stores module instances inside the shared
    ///         <see cref="ModuleContext"/> used by the engine bootstrap process.
    ///     </para>
    ///     <para>
    ///         This class is write-only by design. Module retrieval is performed
    ///         exclusively through <see cref="ModuleContext"/> and
    ///         <see cref="Abstractions.Engine.Core.Modules.Context.IModuleContext"/>.
    ///     </para>
    ///     <para>
    ///         Registration order is controlled by the engine orchestrator.
    ///     /// </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Core</c>.
    ///     </para>
    /// </remarks>
    public class ModuleRegistry : IModuleRegistry
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Registered engine modules indexed by type
        private readonly ModuleContext moduleContext;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="ModuleRegistry"/> class.
        /// </summary>
        /// <param name="moduleContext">
        ///     Shared module context that receives all registered module instances.
        /// </param>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="moduleContext"/> is <see langword="null"/>.
        /// </exception>
        public ModuleRegistry(
            ModuleContext moduleContext
            )
        {
            this.moduleContext = moduleContext;
        }
        // ════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers a module instance into the runtime context.
        /// </summary>
        /// <typeparam name="TModule">
        ///     Module type.
        /// </typeparam>
        /// <param name="runtimeModule">
        ///     Module instance.
        /// </param>
        public void Register<TModule>(
            TModule runtimeModule
            )
            where TModule : class, IModule
        {
            moduleContext.Modules[typeof(TModule)] = runtimeModule;
        }
    }
}
