using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Composition.Module;

namespace TKingEngine.Composition.Context.Modules
{
    /// <summary>
    ///     🧱 Concrete runtime implementation of <see cref="IModuleContext"/> providing
    ///     type-based lookup and resolution of active engine modules.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧠 Acts as the central query store holding module instances indexed by their
    ///         runtime type. Modules are registered during bootstrap composition and accessed
    ///         during runtime execution through generic resolution routines.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IModuleContext"/>
    ///         <seealso cref="IModule"/>
    ///     </para>
    /// </remarks>
    public sealed class ModuleContext : IModuleContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Module;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "ModuleContext";

        /// <summary>📚 <i>Registered engine modules indexed by their runtime type.</i></summary>
        internal Dictionary<Type, IModule> Modules { get; } = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="ModuleContext"/> class
        ///     with the required logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logger instance used for module resolution diagnostics and error reporting.</i></param>
        public ModuleContext(ILogger logger)
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <returns>The registered module instance of type <typeparamref name="TModule"/>.</returns>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the requested module is not registered within the context.
        /// </exception>
        public TModule Get<TModule>() where TModule : class, IModule
        {
            var type = typeof(TModule);

            if (!Modules.TryGetValue(type, out var m))
            {
                string typeName = type.Name;

                logger.Error(
                    LogCategory,
                    LogContext,
                    $"'{typeName}' Not registered."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} '{typeName}' Not registered."
                );
            }

            return (TModule)m;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <returns><b>True</b> if the module exists within the context; otherwise, <b>false</b>.</returns>
        public bool TryGet<TModule>(out TModule? module) where TModule : class, IModule
        {
            if (Modules.TryGetValue(typeof(TModule), out var raw))
            {
                module = (TModule)raw;
                return true;
            }

            module = default;

            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <returns><b>True</b> if the module is registered; otherwise, <b>false</b>.</returns>
        public bool Has<TModule>() where TModule : class, IModule
            => Modules.ContainsKey(typeof(TModule)
        );
    }
}
