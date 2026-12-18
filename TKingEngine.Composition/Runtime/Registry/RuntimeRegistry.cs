using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Loop.Registry;
using TKingEngine.Core.Module;

namespace TKingEngine.Composition.Runtime.Registry
{
    /// <summary>
    ///     🧱 Concrete facade implementation of <see cref="IRuntimeRegistry"/> that forwards
    ///     module system registrations to the internal engine loop builder.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Serves as the operational facade between module lifecycle callbacks and the strongly-typed
    ///         <see cref="IEngineLoopRegistry"/> container. Shields modules from direct loop construction logic.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IRuntimeRegistry"/>
    ///         <seealso cref="IEngineLoopRegistry"/>
    ///     </para>
    /// </remarks>
    public sealed class RuntimeRegistry : IRuntimeRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 <i>Target engine loop registry receiving all runtime system registrations.</i></summary>
        private readonly IEngineLoopRegistry _registry;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="RuntimeRegistry"/> class
        ///     bound to the specified engine loop registry.
        /// </summary>
        /// <param name="registry">🔄 <i>Target engine loop registry instance for system binding.</i></param>
        public RuntimeRegistry(IEngineLoopRegistry registry)
        {
            this._registry = registry;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void RegisterInitializable(IInitializable system)
            => _registry.RegisterInitializable(system);

        public void RegisterRenderInitializable(IInitializable system)
            => _registry.RegisterRenderInitializable(system);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void RegisterPreUpdate(IPreTickable system)
            => _registry.RegisterPreUpdate(system);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void RegisterUpdate(ITickable system)
            => _registry.RegisterUpdate(system);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void RegisterFixedUpdate(IFixedTickable system)
            => _registry.RegisterFixedUpdate(system);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void RegisterPostUpdate(IPostTickable system)
            => _registry.RegisterPostUpdate(system);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void RegisterRender(IRenderable system)
            => _registry.RegisterRenderable(system);

        public void RegisterFramePreparer(IGameFramePreparable system)
            => _registry.RegisterFramePreparer(system);
    }
}
