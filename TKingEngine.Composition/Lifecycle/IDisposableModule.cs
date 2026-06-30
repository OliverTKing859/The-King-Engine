namespace TKingEngine.Composition.Lifecycle
{
    /// <summary>
    ///     ⚙️ Defines a module that supports deterministic resource disposal
    ///     during engine or backend shutdown.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Modules implementing this interface are responsible for releasing
    ///         all owned unmanaged resources, including GPU handles, native memory,
    ///         and driver-allocated objects.
    ///     </para>
    ///     
    ///     <para>
    ///         Disposal is managed exclusively by the orchestrator in reverse
    ///         registration order.
    ///     </para>
    ///     
    ///     <para>
    ///         Modules must not dispose other modules or shared dependencies.
    ///     </para>
    /// </remarks>
    public interface IDisposableModule
    {
        /// <summary>
        ///     ⚙️ Releases all resources owned by this module.
        /// </summary>
        void Dispose();
    }
}
