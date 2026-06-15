namespace TKingEngine.Abstractions.Engine.Core.Runtime.Cycle
{
    /// <summary>
    ///     Defines a module that supports deterministic, ordered resource disposal
    ///     during engine or backend shutdown.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Modules that implement <see cref="IDisposableModule"/> are responsible
    ///         for releasing all unmanaged resources they own — including GPU handles,
    ///         native memory, and driver-allocated objects.
    ///     </para>
    ///
    ///     <para>
    ///         Disposal order is the exclusive concern of the orchestrator that registered
    ///         the module.  Modules must never dispose sibling or parent modules directly.
    ///     </para>
    ///
    ///     <para>
    ///         Implementors should follow REVERSE construction order internally:
    ///         the last resource acquired must be the first resource released.
    ///     </para>
    /// </remarks>
    public interface IDisposableModule
    {
        /// <summary>
        ///     Releases all resources owned by this module.
        /// </summary>
        /// <remarks>
        ///     Called by the orchestrator during the dispose phase.
        ///     Modules are disposed in REVERSE registration order.
        /// </remarks>
        void Dispose();
    }
}
