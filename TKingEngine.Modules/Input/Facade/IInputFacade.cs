namespace TKingEngine.Modules.Input.Facade
{
    /// <summary>
    ///     🤝 Defines the lifecycle contract for the input subsystem facade.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧱 Provides the internal abstraction used by the input manager to
    ///         release facade-owned runtime resources during subsystem teardown.
    ///     </para>
    /// </remarks>
    internal interface IInputFacade
    {
        /// <summary>
        ///     🧹 Releases resources owned by the input facade.
        /// </summary>
        void Dispose();
    }
}
