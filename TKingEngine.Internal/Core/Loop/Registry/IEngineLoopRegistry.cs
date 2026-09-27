using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Internal.Core.Loop.Registry
{
    /// <summary>
    ///     🤝 <b>Lifecycle registration contract</b> defining entry points for attaching systems to engine execution phases.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏛️ Exposes registration operations for initialization, frame processing,
    ///         fixed-step execution, rendering, and resource disposal.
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
        ///     📜 Registers a system for one-time initialization before regular engine execution begins.
        /// </summary>
        /// <param name="target">🟢 <i>Target system participating in the initialization phase.</i></param>
        void RegisterInitializable(IInitializable target);

        void RegisterRenderInitializable(IInitializable target);

        /// <summary>
        ///     📜 Registers a system for pre-tick execution during frame processing.
        /// </summary>
        /// <param name="target">⏱️ <i>Target system participating in the pre-tick phase.</i></param>
        void RegisterPreUpdate(IPreTickable target);

        /// <summary>
        ///     📜 Registers a system for variable-step tick execution.
        /// </summary>
        /// <param name="target">🔄 <i>Target system participating in the main tick phase.</i></param>
        void RegisterUpdate(ITickable target);

        /// <summary>
        ///     📜 Registers a system for fixed-step tick execution.
        /// </summary>
        /// <param name="target">⏱️ <i>Target system participating in the fixed-tick phase.</i></param>
        void RegisterFixedUpdate(IFixedTickable target);

        /// <summary>
        ///     📜 Registers a system for post-tick execution after the main update phase.
        /// </summary>
        /// <param name="target">🔄 <i>Target system participating in the post-tick phase.</i></param>
        void RegisterPostUpdate(IPostTickable target);

        /// <summary>
        ///     📜 Registers a system for render-phase execution.
        /// </summary>
        /// <param name="target">🖥️ <i>Target system participating in the render phase.</i></param>
        void RegisterRenderable(IRenderable target);

        void RegisterFramePreparer(IGameFramePreparable target);

        /// <summary>
        ///     📜 Registers a system for disposal during engine shutdown.
        /// </summary>
        /// <param name="target">🧹 <i>Target system participating in the disposal phase.</i></param>
        void RegisterDisposable(IDisposable target);
    }
}
