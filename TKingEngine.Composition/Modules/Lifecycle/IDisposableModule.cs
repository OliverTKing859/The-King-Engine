namespace TKingEngine.Composition.Modules.Lifecycle
{
    /// <summary>
    ///     Defines the final module-owned resource release phase after <see cref="IShutdownableModule.Shutdown"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Modules implementing this contract are responsible for releasing owned unmanaged resources,
    ///         including GPU handles, native buffers, and driver allocations.
    ///     </para>
    ///     <para>
    ///         The core orchestrator dispatches this phase in reverse registration order.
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
        /// <summary>Releases resources owned by this module after shutdown has completed.</summary>
        void Disposed();
    }
}
