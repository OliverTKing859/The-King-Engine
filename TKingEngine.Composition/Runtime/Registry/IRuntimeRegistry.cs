using TKingEngine.Composition.Modules.Lifecycle;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Composition.Runtime.Registry
{
    /// <summary>
    ///     🤝 Contract for registering runtime execution participants into the engine loop.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the explicit registration surface exposed to modules during their runtime phase.
    ///         Decouples module logic from underlying engine loop registration infrastructure.
    ///     </para>
    ///     <para>
    ///         The registry exposes registration methods corresponding to the engine lifecycle phases
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="RegisterInitializable"/></term>
    ///                 <description>🟢 <i>One-time initializations upon system activation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterPreUpdate"/></term>
    ///                 <description>🕰️ <i>Pre-tick logic executed before main update pass.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterUpdate"/></term>
    ///                 <description>🔄 <i>Continuous frame-based update tick.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterFixedUpdate"/></term>
    ///                 <description>⏱️ <i>Deterministic fixed time step updates (physics/mechanics).</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterPostUpdate"/></term>
    ///                 <description>🕰️ <i>Post-tick cleanup/sync pass executed after main update.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterRender"/></term>
    ///                 <description>🖥️ <i>Rendering and visual submission updates.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IRuntimeableModule"/>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="ITickable"/>
    ///     </para>
    /// </remarks>
    public interface IRuntimeRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a system for the one-time engine initialization phase.
        /// </summary>
        /// <param name="system">🟢 <i>System instance implementing <see cref="IInitializable"/>.</i></param>
        void RegisterInitializable(IInitializable system);

        void RegisterRenderInitializable(IInitializable system);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a system for the pre-update phase executed before main logic.
        /// </summary>
        /// <param name="system">🕰️ <i>System instance participating in the pre-update tick (<see cref="IPreTickable"/>).</i></param>
        void RegisterPreUpdate(IPreTickable system);
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a lifecycle participant for the variable frame update phase.
        /// </summary>
        /// <param name="system">🔄 <i>System instance participating in the frame update tick (<see cref="ITickable"/>).</i></param>
        void RegisterUpdate(ITickable system);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a system for the fixed-time accumulator update phase.
        /// </summary>
        /// <param name="system">⏱️ <i>System instance participating in the deterministic fixed tick (<see cref="IFixedTickable"/>).</i></param>
        void RegisterFixedUpdate(IFixedTickable system);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a system for the post-update phase executed after main logic.
        /// </summary>
        /// <param name="system">🕰️ <i>System instance participating in the post-update tick (<see cref="IPostTickable"/>).</i></param>
        void RegisterPostUpdate(IPostTickable system);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a system for the rendering phase executed during frame generation.
        /// </summary>
        /// <param name="system">🖥️ <i>System instance participating in the render pass (<see cref="IRenderable"/>).</i></param>
        void RegisterRender(IRenderable system);

        void RegisterFramePreparer(IGameFramePreparable system);
    }
}
