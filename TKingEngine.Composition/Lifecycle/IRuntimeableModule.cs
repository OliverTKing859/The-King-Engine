using TKingEngine.Composition.Registry.Runtime;

namespace TKingEngine.Composition.Lifecycle
{
    /// <summary>
    ///     ⚙️ Defines a module that participates in the engine runtime phase
    ///     by registering systems into the centralized runtime registry.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Runtime modules describe behavior without knowledge of execution
    ///         order or loop orchestration.
    ///     </para>
    ///     
    ///     <para>
    ///         The orchestrator is responsible for execution ordering and system routing.
    ///     </para>
    /// </remarks>
    public interface IRuntimeableModule
    {
        /// <summary>
        ///     ⚙️ Registers runtime systems into the provided registry.
        /// </summary>
        /// <param name="registry">
        ///     Central runtime registry provided by the orchestrator.
        /// </param>
        void Runtime(IRuntimeRegistry registry);
    }
}
