namespace TKingEngine.Abstractions.Module.Input.Context
{
    /// <summary>
    ///     🤝 <b>Contract</b> representing a named input context that groups associated action map identifiers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <b>input context</b> groups multiple action map identifiers into logical operational states
    ///         (e.g., Gameplay, UI, Dialogue) to allow coordinated activation and deactivation.
    ///     </para>
    ///     <para>
    ///         The context definition itself does not track activation state.
    ///         Runtime activation behavior is controlled by the <see cref="IInputContextService"/>
    ///         and remains additive unless explicitly disabled.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="TKingEngine.Abstractions.Module.Input.API.IInputContextService"/>
    ///     </para>
    /// </remarks>
    public interface IInputContext
    {
        /// <summary>📄 Unique name identifier of the input context.</summary>
        string Name { get; }

        /// <summary>📦 Read-only list of action map names controlled by this context.</summary>
        IReadOnlyList<string> MapNames { get; }
    }
}
