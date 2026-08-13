namespace TKingEngine.Abstractions.Module.Input.Context
{
    /// <summary>
    ///     🤝 <b>Contract</b> representing a named input context and its allowed action maps.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An input context defines a complete whitelist of action maps that are
    ///         permitted to participate in input evaluation.
    ///     </para>
    ///     <para>
    ///         The context does not track activation state. Selecting a context replaces
    ///         the current input state with the maps defined by this whitelist.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="Context.IInputMapContextService" />
    ///     </para>
    /// </remarks>
    public interface IInputMapContext
    {
        /// <summary>📄 Unique name identifier of the input context.</summary>
        string Name { get; }

        /// <summary>📋 Read-only whitelist containing the action maps permitted for this input context.</summary>
        IReadOnlyList<string> MapNames { get; }
    }
}
