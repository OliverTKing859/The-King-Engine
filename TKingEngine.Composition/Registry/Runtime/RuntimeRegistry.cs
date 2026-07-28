using TKingEngine.Abstractions.Core.Lifecycle;
using TKingEngine.Abstractions.Core.Loop;

namespace TKingEngine.Composition.Registry.Runtime
{
    /// <summary>
    ///     Internal bridge between <see cref="IRuntimeRegistry"/> and
    ///     <see cref="IEngineLoopRegistry"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Forwards lifecycle registrations from engine modules directly to the 
    ///         strongly-typed <see cref="IEngineLoopRegistry"/> API.
    ///     </para>
    ///     <para>
    ///         Modules remain fully decoupled from <c>EngineLoopBuilder</c>
    ///         and all lifecycle interfaces (<c>IInitializable</c>, <c>IPreTickable</c>, etc.).
    ///     </para>
    /// </remarks>
    public sealed class RuntimeRegistry : IRuntimeRegistry
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Engine loop builder — target for all runtime registrations.
        private readonly IEngineLoopRegistry builder;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="RuntimeRegistry"/> class.
        /// </summary>
        /// <param name="builder">
        ///     The target engine loop builder where runtime systems are registered.
        /// </param>
        public RuntimeRegistry(IEngineLoopRegistry builder)
        {
            this.builder = builder;
        }

        // ════════════════════════════════════════════════════════════
        // REGISTERS
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void RegisterInitializable(IInitializable system)
            => builder.RegisterInitializable(system);

        /// <inheritdoc/>
        public void RegisterPreUpdate(IPreTickable system)
            => builder.RegisterPreUpdate(system);

        /// <inheritdoc/>
        public void RegisterUpdate(ITickable system)
            => builder.RegisterUpdate(system);

        /// <inheritdoc/>
        public void RegisterFixedUpdate(IFixedTickable system)
            => builder.RegisterFixedUpdate(system);

        /// <inheritdoc/>
        public void RegisterPostUpdate(IPostTickable system)
            => builder.RegisterPostUpdate(system);

        /// <inheritdoc/>
        public void RegisterRender(IRenderable system)
            => builder.RegisterRenderable(system);
    }
}
