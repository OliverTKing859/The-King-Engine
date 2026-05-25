using TKingEngine.Abstractions.Engine.Core.Lifecycle;
using TKingEngine.Abstractions.Engine.Core.Loop;

using TKingEngine.Core.Engine.Lifecycle;

namespace TKingEngine.Core.Engine.Loop
{
    /// <summary>
    ///     Provides a registration interface for attaching systems
    ///     to the engine lifecycle execution pipeline.
    /// </summary>
    /// <remarks>
    ///     The loop builder acts as a lightweight forwarding layer
    ///     between engine runtime systems and the internal
    ///     <see cref="EngineLifecycle"/> registry.
    ///     
    ///     ⚠️ Main-thread only.
    ///     Coordinates the engine execution pipeline and lifecycle dispatch.
    /// </remarks>
    public sealed class EngineLoopBuilder : IEngineLoopBuilder
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Central engine lifecycle registry
        private readonly EngineLifecycle engineLifecycle;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the
        ///     <see cref="EngineLoopBuilder"/> class.
        /// </summary>
        /// <param name="lifecycle">
        ///     Engine lifecycle registry used for runtime phase registration.
        /// </param>
        public EngineLoopBuilder(EngineLifecycle lifecycle)
        { 
            engineLifecycle = lifecycle;
        }

        // ════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void RegisterInitializable(IInitializable target)
            => engineLifecycle.Register(target);

        /// <inheritdoc />
        public void RegisterPreUpdate(IPreTickable target)
            => engineLifecycle.RegisterPreUpdate(target);

        /// <inheritdoc />
        public void RegisterUpdate(ITickable target)
            => engineLifecycle.RegisterUpdate(target);

        /// <inheritdoc />
        public void RegisterPostUpdate(IPostTickable target)
            => engineLifecycle.RegisterPostUpdate(target);

        /// <inheritdoc />
        public void RegisterRenderable(IRenderable target)
            => engineLifecycle.RegisterRender(target);

        /// <inheritdoc />
        public void RegisterDisposable(IDisposable target)
            => engineLifecycle.Register(target);
    }
}
