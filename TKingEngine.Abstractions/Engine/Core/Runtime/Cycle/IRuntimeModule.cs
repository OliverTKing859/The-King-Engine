using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;

namespace TKingEngine.Abstractions.Engine.Core.Runtime.Cycle
{
    /// <summary>
    ///     Defines a module that participates in the engine runtime phase
    ///     by declaring its systems to the centralized <see cref="IRuntimeRegistry"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Modules implementing <see cref="IRuntimeModule"/> declare their
    ///         runtime behavior without knowledge of <c>EngineLoopBuilder</c>
    ///         or execution order.
    ///     </para>
    ///     <para>
    ///         Registration order and loop routing are the exclusive concern
    ///         of <c>EngineOrchestrator</c>.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public interface IRuntimeModule
    {
        /// <summary>
        ///     Declares the module's runtime systems to the provided registry.
        /// </summary>
        /// <param name="registry">
        ///     The centralized registry supplied exclusively by the orchestrator.
        ///     Modules must not cache or retain this reference.
        /// </param>
        void Runtime(IRuntimeRegistry registry);
    }
}
