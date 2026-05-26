using TKingEngine.Abstractions.Engine.Modules.Context;

namespace TKingEngine.Abstractions.Engine.Modules.Lifecycle
{
    /// <summary>
    /// Defines a module that supports dependency wiring
    /// during the engine initialization process.
    /// </summary>
    public interface IWireableModule
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Wires the module into the engine module context.
        /// </summary>
        /// <param name="context">
        /// The engine module context used to resolve
        /// dependencies and shared systems.
        /// </param>
        void Wire(IEngineModuleContext context);
    }
}
