using TKingEngine.Abstractions.Core.Lifecycle;
using TKingEngine.Abstractions.Core.Loop;

using TKingEngine.Core.Lifecycle;

namespace TKingEngine.Core.Loop
{
    /// <summary>
    ///     🧱 <b>Lifecycle registration forwarding layer</b> routing subsystem instances into the internal engine registry.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Serves as an API wrapper that decouples application modules from directly manipulating the internal <see cref="EngineLifecycle"/> registry:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="RegisterInitializable"/></term>
    ///                 <description>🟢 <i>Forwards startup setup components to the initialization pipeline.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterPreUpdate"/></term>
    ///                 <description>⏱️ <i>Forwards early-frame components to the pre-tick execution phase.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterUpdate"/></term>
    ///                 <description>🔄 <i>Forwards components to the main tick update phase.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterFixedUpdate"/></term>
    ///                 <description>⏱️ <i>Forwards fixed-step components to the fixed tick update phase.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterPostUpdate"/></term>
    ///                 <description>⏱️ <i>Forwards late-frame components to the post-tick phase.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterRenderable"/></term>
    ///                 <description>🔄 <i>Forwards rendering participants to the interpolated render phase.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterDisposable"/></term>
    ///                 <description>🧹 <i>Forwards resource-holding components for orderly shutdown disposal.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         ⛔ Main-Thread <b>ONLY</b>. Intended for registration during engine startup on the main thread.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IEngineLoopRegistry"/>
    ///         <seealso cref="EngineLifecycle"/>
    ///     </para>
    /// </remarks>
    public sealed class EngineLoopRegistry : IEngineLoopRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🩷 <i>Internal engine lifecycle registry backing all phase subscriptions.</i></summary>
        private readonly EngineLifecycle engineLifecycle;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineLoopRegistry"/> class.
        /// </summary>
        /// <remarks>
        ///     Binds the builder instance directly to a targeted <see cref="EngineLifecycle"/> registry.
        /// </remarks>
        /// <param name="lifecycle">🩷 Internal engine lifecycle registry executing tick dispatching.</param>
        public EngineLoopRegistry(EngineLifecycle lifecycle)
        { 
            engineLifecycle = lifecycle;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Delegates startup registration directly to <see cref="EngineLifecycle.Register(IInitializable)"/>.
        /// </remarks>
        public void RegisterInitializable(IInitializable target)
            => engineLifecycle.Register(target);

        /// <inheritdoc />
        /// <remarks>
        ///     Delegates pre-update registration directly to <see cref="EngineLifecycle.RegisterPreUpdate(IPreTickable)"/>.
        /// </remarks>
        public void RegisterPreUpdate(IPreTickable target)
            => engineLifecycle.RegisterPreUpdate(target);

        /// <inheritdoc />
        /// <remarks>
        ///     Delegates update registration directly to <see cref="EngineLifecycle.RegisterUpdate(ITickable)"/>.
        /// </remarks>
        public void RegisterUpdate(ITickable target)
            => engineLifecycle.RegisterUpdate(target);

        /// <inheritdoc />
        /// <remarks>
        ///     Delegates fixed-step update registration directly to <see cref="EngineLifecycle.RegisterUpdate(ITickable)"/>.
        /// </remarks>
        public void RegisterFixedUpdate(IFixedTickable target)
            => engineLifecycle.RegisterFixedUpdate(target);

        /// <inheritdoc />
        /// <remarks>
        ///     Delegates post-update registration directly to <see cref="EngineLifecycle.RegisterPostUpdate(IPostTickable)"/>.
        /// </remarks>
        public void RegisterPostUpdate(IPostTickable target)
            => engineLifecycle.RegisterPostUpdate(target);

        /// <inheritdoc />
        /// <remarks>
        ///     Delegates render registration directly to <see cref="EngineLifecycle.RegisterRender(IRenderable)"/>.
        /// </remarks>
        public void RegisterRenderable(IRenderable target)
            => engineLifecycle.RegisterRender(target);

        /// <inheritdoc />
        /// <remarks>
        ///     Delegates disposal registration directly to <see cref="EngineLifecycle.Register(IDisposable)"/>.
        /// </remarks>
        public void RegisterDisposable(IDisposable target)
            => engineLifecycle.Register(target);
    }
}
