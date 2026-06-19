using TKingEngine.Abstractions.Engine.Core.Lifecycle;
using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;

namespace TKingEngine.Core.Engine.Runtime
{
    /// <summary>
    ///     Internal bridge between <see cref="IRuntimeRegistry"/> and
    ///     <see cref="IEngineLoopBuilder"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Forwards lifecycle registrations from engine modules directly to the 
    ///         strongly-typed <see cref="IEngineLoopBuilder"/> API.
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
        private readonly IEngineLoopBuilder builder;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="RuntimeRegistry"/> class.
        /// </summary>
        /// <param name="builder">
        ///     The target engine loop builder where runtime systems are registered.
        /// </param>
        public RuntimeRegistry(IEngineLoopBuilder builder)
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
        public void RegisterPostUpdate(IPostTickable system)
            => builder.RegisterPostUpdate(system);

        /// <inheritdoc/>
        public void RegisterRender(IRenderable system)
            => builder.RegisterRenderable(system);
    }
}
