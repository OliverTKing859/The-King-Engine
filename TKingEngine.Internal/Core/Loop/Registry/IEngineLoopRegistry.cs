using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Internal.Core.Loop.Registry
{
    /// <summary>
    ///     🤝 <b>Lifecycle registration contract</b> defining methods to attach systems to execution phases.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏛️ Exposes fine-grained registration entry points for systems participating in initialization, frame ticks, rendering, and teardown.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related contracts:</i>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="IPreTickable"/>
    ///         <seealso cref="ITickable"/>
    ///         <seealso cref="IFixedTickable"/>
    ///         <seealso cref="IPostTickable"/>
    ///         <seealso cref="IRenderable"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    public interface IEngineLoopRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTRATION CONTRACTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a system for one-time initialization before the main execution loop starts.
        /// </summary>
        /// <param name="target">🟢 <i>Target system implementing the startup setup contract.</i></param>
        void RegisterInitializable(IInitializable target);

        /// <summary>
        ///     📜 Registers a system for early frame execution prior to main updates.
        /// </summary>
        /// <param name="target">⏱️ <i>Target system executing pre-update state preparation.</i></param>
        void RegisterPreUpdate(IPreTickable target);

        /// <summary>
        ///     📜 Registers a system for deterministic variable update execution.
        /// </summary>
        /// <param name="target">🔄 <i>Target system driven by time intervals.</i></param>
        void RegisterUpdate(ITickable target);

        /// <summary>
        ///     📜 Registers a system for deterministic fixed-step update execution.
        /// </summary>
        /// <param name="target">🔄 <i>Target system driven by fixed time step intervals.</i></param>
        void RegisterFixedUpdate(IFixedTickable target);

        /// <summary>
        ///     📜 Registers a system for late frame cleanup after main updates conclude.
        /// </summary>
        /// <param name="target">⏱️ <i>Target system executing post-update tasks.</i></param>
        void RegisterPostUpdate(IPostTickable target);

        /// <summary>
        ///     📜 Registers a system for sub-step visual interpolation rendering.
        /// </summary>
        /// <param name="target">🔄 <i>Target system issuing draw instructions during render ticks.</i></param>
        void RegisterRenderable(IRenderable target);

        /// <summary>
        ///     📜 Registers a resource-holding system for orderly shutdown disposal.
        /// </summary>
        /// <param name="target">🧹 <i>Target system releasing managed or native resources during engine teardown.</i></param>
        void RegisterDisposable(IDisposable target);
    }
}
