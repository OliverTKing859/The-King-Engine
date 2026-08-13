using TKingEngine.Abstractions.Module.Input.Context;

namespace TKingEngine.Abstractions.Module.Input.API
{    
    /// <summary>
    ///     🤝 <b>Public API contract</b> for registering and selecting input contexts.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Input contexts define complete input states through a whitelist of
    ///         action maps that are permitted to participate in frame evaluation.
    ///     </para>
    ///     <para>
    ///         Registering a context associates a typed
    ///         <see cref="InputContextHandle"/> with its permitted action maps.
    ///         Selecting a context through <see cref="SetContext"/> replaces the
    ///         previously selected input state.
    ///     </para>
    ///     <para>
    ///         The caller does not need to explicitly enable or disable individual
    ///         contexts or action maps. The engine automatically reconciles the
    ///         registered maps with the selected context's whitelist.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputMapContext"/>
    ///         <seealso cref="InputContextHandle"/>
    ///         <seealso cref="IInputMapContextService"/>
    ///     </para>
    /// </remarks>
    public interface IInputContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONTEXT REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers an input context together with its action-map whitelist.
        /// </summary>
        /// <param name="handle">🗺️ <i>Typed identifier representing the input context.</i></param>
        /// <param name="mapNames">📄 <i>Names of the action maps permitted when this context is selected.</i></param>
        /// <remarks>
        ///     <para>
        ///         The specified maps form the complete whitelist for the context.
        ///         Action maps not contained in this collection are not permitted to
        ///         participate in input evaluation while the context is selected.
        ///     </para>
        /// </remarks>
        void RegisterContext(
            InputContextHandle handle,
            params string[] mapNames
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // CONTEXT SELECTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Selects the specified input context as the current input state.
        /// </summary>
        /// <param name="handle">🗺️ <i>Handle of the context to select.</i></param>
        /// <remarks>
        ///     <para>
        ///         Selecting a context replaces the previously selected input state.
        ///     </para>
        ///     <para>
        ///         The engine automatically determines which action maps become
        ///         permitted, remain permitted, or are removed from the active
        ///         evaluation set according to the context's whitelist.
        ///     </para>
        ///     <para>
        ///         No explicit enable or disable operation is required by the caller.
        ///     </para>
        /// </remarks>
        void SetContext(InputContextHandle handle);
    }
}
