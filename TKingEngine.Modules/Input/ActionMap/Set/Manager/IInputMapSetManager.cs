using TKingEngine.API.Module.Input.Map.Handle;

using TKingEngine.Modules.Input.Map.Set;

namespace TKingEngine.Modules.Input.ActionMap.Set.Manager
{

    /// <summary>
    ///     🤝 <b>Input context management contract</b> for registering input contexts
    ///     and selecting the context currently used for input evaluation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 An input context represents a complete whitelist of action map
    ///         identifiers that are permitted to participate in input evaluation.
    ///     </para>
    ///
    ///     <para>
    ///         🗺️ The manager provides operations for registering context definitions,
    ///         selecting a registered context, and querying the currently selected context.
    ///     </para>
    ///
    ///     <para>
    ///         🩷 Selecting a context replaces the previously selected input state.
    ///         Individual action maps are not manually enabled or disabled through
    ///         this contract.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInputMapSet" />
    ///         <seealso cref="InputMapSetHandle" />
    ///     </para>
    /// </remarks>
    internal interface IInputMapSetManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🗺️ Currently selected input context used for input evaluation.</summary>
        /// <value>
        ///     The selected <see cref="IInputMapSet"/>, or <c>null</c> when no context
        ///     has been selected.
        /// </value>
        IInputMapSet CurrentMapSet { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTER CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers an input context with the specified action map identifiers.
        /// </summary>
        /// <param name="handle">🧩 <i>Handle identifying the input context.</i></param>
        /// <param name="mapNames">📋 <i>Action map identifiers permitted by the context.</i></param>
        void RegisterMapSet(InputMapSetHandle handle, params string[] mapNames);

        // ════════════════════════════════════════════════════════════════════════════════
        // SET CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Selects a previously registered input context as the active context.
        /// </summary>
        /// <param name="handle">🧩 <i>Handle identifying the context to select.</i></param>
        void SetActiveMapSet(InputMapSetHandle handle);

    }
}
