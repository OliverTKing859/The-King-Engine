namespace TKingEngine.Modules.Input.Map.Set
{
    /// <summary>
    ///     🤝 <b>Input context contract</b> defining a named set of action maps
    ///     permitted for input evaluation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 An input context provides a <b>read-only whitelist</b> of action map
    ///         identifiers that may participate in input evaluation.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 The context represents only the <b>definition of the allowed maps</b>.
    ///         It does not contain or manage activation state.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related type:</i>
    ///         <seealso cref="ActionMap.Set.Manager.IInputMapSetManager" />
    ///     </para>
    /// </remarks>
    internal interface IInputMapSet
    {
        /// <summary>📄 Unique identifier of the input context.</summary>
        string Name { get; }

        /// <summary>📋 Read-only collection of action map identifiers permitted by the input context.</summary>
        IReadOnlyList<string> MapNames { get; }
    }
}
