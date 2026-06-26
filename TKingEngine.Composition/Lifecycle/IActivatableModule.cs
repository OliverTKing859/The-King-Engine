using TKingEngine.Composition.Services;

namespace TKingEngine.Composition.Lifecycle
{
    /// <summary>
    ///     Defines a module that supports runtime activation
    ///     during the engine startup sequence.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="Activate"/> is invoked by the orchestrator after the
    ///         platform window and GPU context are fully initialised (post-Loaded).
    ///     </para>
    ///     <para>
    ///         Modules perform device binding and resource acquisition here.
    ///         Loop system registration must <b>not</b> occur in this phase;
    ///         implement <see cref="IRuntimeModule"/> for that purpose.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public interface IActivatableModule
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Activates the module's runtime resources and platform bindings.
        /// </summary>
        /// <remarks>
        ///     Called once by the orchestrator when the window is fully loaded.
        ///     Must not register loop systems — use
        ///     <see cref="IRuntimeModule.Runtime"/> instead.
        /// </remarks>
        void Activate(
            IModuleServices services
            );
    }
}
