namespace TKingEngine.Composition.Modules.Lifecycle
{
    /// <summary>
    ///     🤝 Defines a module that handles <b>deterministic resource cleanup</b>
    ///     during Phase 7 (Dispose) of the engine shutdown sequence.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Modules implementing this contract are responsible for releasing owned unmanaged resources,
    ///         including GPU handles, native buffers, and driver allocations.
    ///     </para>
    ///     <para>
    ///         Disposal is executed exclusively by the orchestrator in <b>reverse registration order</b>.
    ///     </para>
    ///     <para>
    ///         ⚠️ Modules must <b>NOT</b> manually dispose sibling modules or shared external dependencies.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IRuntimeableModule"/>
    ///     </para>
    /// </remarks>
    public interface IDisposableModule
    {
        /// <summary>🧹 Releases resources owned by the module during shutdown.</summary>
        void Dispose();
    }
}
