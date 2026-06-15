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
    ///         Accepts <see langword="object"/> registrations from modules and
    ///         routes them to the strongly-typed <see cref="IEngineLoopBuilder"/>
    ///         API via explicit cast.
    ///     </para>
    ///     <para>
    ///         Modules remain fully decoupled from <c>EngineLoopBuilder</c>
    ///         and all lifecycle interfaces (<c>IInitializable</c>, <c>IPreTickable</c>, etc.).
    ///     </para>
    /// </remarks>
    public sealed class EngineRuntimeRegistry : IRuntimeRegistry
    {
        // ═══ Engine loop builder — target for all runtime registrations.
        private readonly IEngineLoopBuilder builder;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="builder"></param>
        public EngineRuntimeRegistry(IEngineLoopBuilder builder)
        {
            this.builder = builder;
        }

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
