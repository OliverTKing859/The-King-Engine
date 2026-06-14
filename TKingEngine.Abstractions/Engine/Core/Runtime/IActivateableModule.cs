using TKingEngine.Abstractions.Engine.Core.Loop;

namespace TKingEngine.Abstractions.Engine.Core.Runtime
{
    /// <summary>
    ///     Defines a module that supports runtime activation
    ///     during the engine startup sequence.
    /// </summary>
    public interface IActivateableModule
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Activates the module and registers
        ///     runtime execution behavior.
        /// </summary>
        /// <param name="loop">
        ///     The engine loop builder used to register
        ///     execution callbacks and runtime systems.
        /// </param>
        void Activate(IEngineLoopBuilder loop);
    }
}
