using TKingEngine.Composition.Context;
using TKingEngine.Composition.Services;

namespace TKingEngine.Composition.Lifecycle
{
    /// <summary>
    ///     ⚙️ Defines a module that participates in dependency wiring
    ///     during engine initialization.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Wiring connects the module to the shared engine context,
    ///         enabling dependency resolution and inter-module communication.
    ///     </para>
    /// </remarks>
    public interface IWireableModule
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Wires the module into the engine context.
        /// </summary>
        /// <param name="context">
        ///     Shared module context used for dependency resolution.
        /// </param>
        void Wire(
            IModuleContext  context,
            IModuleServices services
        );
    }
}
