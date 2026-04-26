using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Logger;

namespace TKingEngine.Core.Engine
{
    /// <summary>
    ///     Maintains ordered registries for each engine phase and dispatches
    ///     calls to registered systems at the appropriate point in the frame.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Systems opt in to individual phases by registering with the corresponding
    ///         <c>Register*</c> method. A system may register for multiple phases
    ///         (e.g. both <see cref="RegisterPreUpdate"/> and <see cref="Register(IDisposable)"/>).
    ///     </para>
    ///     <para>
    ///         Execution order within each phase matches registration order, except for
    ///         <see cref="DisposeAll"/>, which iterates in reverse to mirror a stack-unwind pattern.
    ///     </para>
    ///     <para>
    ///         Phase summary:
    ///         <list type="table">
    ///             <listheader><term>Phase</term><description>Typical participants</description></listheader>
    ///             <item><term>Init</term><description>All systems — GPU resources, audio, input.</description></item>
    ///             <item><term>PreUpdate</term><description>Input polling, time sync.</description></item>
    ///             <item><term>Update (fixed)</term><description>Physics, deterministic simulation.</description></item>
    ///             <item><term>PostUpdate</term><description>Dirty-flag flush, mesh rebuild.</description></item>
    ///             <item><term>Render</term><description>Draw calls, UI overlay.</description></item>
    ///             <item><term>Dispose</term><description>All systems — GPU cleanup, file handles.</description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Core</c>.
    ///         Depends only on interfaces from <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public sealed class EngineLifecycle
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly ILogger logger;

        private readonly List<IInitializable> initializables = [];
        private readonly List<IDisposable>    disposables    = [];
        private readonly List<IPreTickable>   preTickable    = [];
        private readonly List<ITickable>      tickable       = [];
        private readonly List<IPostTickable>  postTickable   = [];
        private readonly List<IRenderable>    render         = [];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the lifecycle manager.
        /// </summary>
        /// <param name="logger">Logger for init and dispose diagnostics.</param>
        public EngineLifecycle(ILogger logger)
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // REGISTRIERUNG
        // ════════════════════════════════════════════════════════════
        /// <summary>Registers <paramref name="system"/> to receive an <c>Initialize</c> call during <see cref="InitializeAll"/>.</summary>
        /// <param name="system">The system to initialise.</param>
        public void Register(IInitializable system) 
            => initializables.Add(system);

        /// <summary>Registers <paramref name="system"/> to receive a <c>Dispose</c> call during <see cref="DisposeAll"/>.</summary>
        /// <param name="system">The system to dispose.</param>
        public void Register(IDisposable system)
            => disposables.Add(system);

        /// <summary>Registers <paramref name="system"/> to receive a pre-tick call each frame (e.g. input polling).</summary>
        /// <param name="system">The system to pre-tick.</param>
        public void RegisterPreUpdate(IPreTickable system)
            => preTickable.Add(system);

        /// <summary>Registers <paramref name="system"/> to receive a fixed-step tick (e.g. physics).</summary>
        /// <param name="system">The system to tick.</param>
        public void RegisterUpdate(ITickable system)
            => tickable.Add(system);

        /// <summary>Registers <paramref name="system"/> to receive a post-tick call each frame (e.g. dirty-flag flush).</summary>
        /// <param name="system">The system to post-tick.</param>
        public void RegisterPostUpdate(IPostTickable system)
            => postTickable.Add(system);

        /// <summary>Registers <paramref name="system"/> to receive a render call each frame.</summary>
        /// <param name="system">The system to render.</param>
        public void RegisterRender(IRenderable system)
            => render.Add(system);

        // ════════════════════════════════════════════════════════════
        // EXECUTION
        // ════════════════════════════════════════════════════════════
        // ═══ Initialization
        /// <summary>
        ///     Calls <c>Initialize</c> on every registered <see cref="IInitializable"/>
        ///     in registration order.
        /// </summary>
        /// <remarks>Should be called exactly once, during the window-loaded callback.</remarks>
        public void InitializeAll()
        {
            logger.Info("[LIFECYCLE] Initializing all systems.");
            for (int i = 0; i < initializables.Count; i++)
                initializables[i].Initialize();
        }

        // ════════════════════════════════════════════════════════════
        // ═══ Dispose
        /// <summary>
        ///     Calls <c>Dispose</c> on every registered <see cref="IDisposable"/>
        ///     in reverse registration order (stack-unwind semantics).
        /// </summary>
        /// <remarks>Should be called exactly once, during the window-close callback.</remarks>
        public void DisposeAll()
        {
            logger.Info("[LIFECYCLE] Disposing all systems.");
            for (int i = disposables.Count - 1; i >= 0; i--)
                disposables[i].Dispose();
        }

        // ════════════════════════════════════════════════════════════
        // ═══ PreUpdate   → Input, Time
        /// <summary>
        ///     Dispatches the pre-tick phase to all registered <see cref="IPreTickable"/> systems.
        /// </summary>
        /// <param name="delta">Variable frame delta time in seconds.</param>
        public void TickPre(double delta)
        {
            for (int i = 0; i < preTickable.Count; i++)
                preTickable[i].TickPre(delta);
        }

        // ════════════════════════════════════════════════════════════
        // ═══ Update      → Gameplay, Physics (fixed-step)
        /// <summary>
        ///     Dispatches the fixed update tick to all registered <see cref="ITickable"/> systems.
        ///     Called zero or more times per variable frame depending on the fixed accumulator.
        /// </summary>
        /// <param name="delta">Fixed delta time in seconds.</param>
        public void TickUpdate(double delta)
        {
            for (int i = 0; i < tickable.Count; i++)
                tickable[i].Tick(delta);
        }

        // ════════════════════════════════════════════════════════════
        // ═══ PostUpdate  → Cleanup, Mesh rebuild
        /// <summary>
        ///     Dispatches the post-tick phase to all registered <see cref="IPostTickable"/> systems.
        /// </summary>
        /// <param name="delta">Variable frame delta time in seconds.</param>
        public void TickPost(double delta)
        {
            for (int i = 0; i < postTickable.Count; i++)
                postTickable[i].TickPost(delta);
        }

        // ════════════════════════════════════════════════════════════
        // ═══ Render      → Draw calls, UI overlay
        /// <summary>
        ///     Dispatches the render phase to all registered <see cref="IRenderable"/> systems.
        /// </summary>
        /// <param name="alpha">
        ///     Interpolation alpha in [0, 1] for sub-step smoothing.
        ///     Derived from the fixed-step accumulator remainder.
        /// </param>
        public void Render(double alpha)
        {
            for (int i = 0; i < render.Count; i++)
                render[i].Render(alpha);
        }
    }
}
