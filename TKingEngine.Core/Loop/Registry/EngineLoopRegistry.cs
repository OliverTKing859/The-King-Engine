using TKingEngine.Core.Lifecycle;

using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Loop.Registry;

namespace TKingEngine.Core.Loop.Registry
{
    /// <summary>
    ///     🧱 <b>Lifecycle registration forwarding layer</b> routing subsystem instances into the internal engine lifecycle registry.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Provides the application-facing registration layer for attaching systems
    ///         to the individual engine execution phases without directly exposing
    ///         the underlying <see cref="EngineLifecycle"/> registry.
    ///     </para>
    ///
    ///     <para>
    ///         📜 Registration requests are forwarded directly to the corresponding
    ///         lifecycle registration operation.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces and classes:</i>
    ///         <seealso cref="IEngineLoopRegistry"/>
    ///         <seealso cref="EngineLifecycle"/>
    ///     </para>
    /// </remarks>
    internal sealed class EngineLoopRegistry : IEngineLoopRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🩷 <i>Internal engine lifecycle registry receiving forwarded system registrations.</i></summary>
        private readonly EngineLifecycle engineLifecycle;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 <b>Initializes a new instance</b> of the <see cref="EngineLoopRegistry"/> class.
        /// </summary>
        /// <remarks>
        ///     🔗 Associates the registry with the supplied <see cref="EngineLifecycle"/>
        ///     instance used as the underlying registration target.
        /// </remarks>
        /// <param name="lifecycle">🩷 <i>Engine lifecycle registry receiving system registrations.</i></param>
        public EngineLoopRegistry(EngineLifecycle lifecycle)
        { 
            engineLifecycle = lifecycle;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🟢 Forwards registration to <see cref="EngineLifecycle.Register(IInitializable)"/>.
        /// </remarks>
        public void RegisterInitializable(IInitializable target)
            => engineLifecycle.Register(target);

        public void RegisterRenderInitializable(IInitializable target)
            => engineLifecycle.RegisterRenderInitializable(target);

        /// <inheritdoc />
        /// <remarks>
        ///     ⏱️ Forwards registration to <see cref="EngineLifecycle.RegisterPreUpdate(IPreTickable)"/>.
        /// </remarks>
        public void RegisterPreUpdate(IPreTickable target)
            => engineLifecycle.RegisterPreUpdate(target);

        /// <inheritdoc />
        /// <remarks>
        ///     🔄 Forwards registration to <see cref="EngineLifecycle.RegisterUpdate(ITickable)"/>.
        /// </remarks>
        public void RegisterUpdate(ITickable target)
            => engineLifecycle.RegisterUpdate(target);

        /// <inheritdoc />
        /// <remarks>
        ///     ⏱️ Forwards registration to <see cref="EngineLifecycle.RegisterFixedUpdate(IFixedTickable)"/>.
        /// </remarks>
        public void RegisterFixedUpdate(IFixedTickable target)
            => engineLifecycle.RegisterFixedUpdate(target);

        /// <inheritdoc />
        /// <remarks>
        ///     ⏱️ Forwards registration to <see cref="EngineLifecycle.RegisterPostUpdate(IPostTickable)"/>.
        /// </remarks>
        public void RegisterPostUpdate(IPostTickable target)
            => engineLifecycle.RegisterPostUpdate(target);

        /// <inheritdoc />
        /// <remarks>
        ///     🖥️ Forwards registration to <see cref="EngineLifecycle.RegisterRender(IRenderable)"/>.
        /// </remarks>
        public void RegisterRenderable(IRenderable target)
            => engineLifecycle.RegisterRender(target);

        public void RegisterFramePreparer(IGameFramePreparable target)
            => engineLifecycle.RegisterFramePreparer(target);

        /// <inheritdoc />
        /// <remarks>
        ///     🧹 Forwards registration to <see cref="EngineLifecycle.Register(IDisposable)"/>.
        /// </remarks>
        public void RegisterDisposable(IDisposable target)
            => engineLifecycle.Register(target);
    }
}
