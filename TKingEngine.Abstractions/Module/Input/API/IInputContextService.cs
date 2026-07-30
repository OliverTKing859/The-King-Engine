using TKingEngine.Abstractions.Module.Input.Context.Handle;

namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🤝 <b>Service contract</b> providing registration and activation management of input contexts.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides operations to register, enable, and disable grouped action-map states
    ///         across the engine. Used for controlling runtime input availability
    ///         during game state transitions.
    ///     </para>
    ///     <para>
    ///         Contexts remain additive while simultaneously enabled unless explicitly disabled.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="TKingEngine.Abstractions.Module.Input.Context.IInputContext"/>
    ///         <seealso cref="InputContextHandle"/>
    ///     </para>
    /// </remarks>
    public interface IInputContextService
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONTEXT REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a new input context handle mapped to a set of controlled action map names.
        /// </summary>
        /// <param name="handle">🗺️ <i>Typed identifier handle representing the context.</i></param>
        /// <param name="mapNames">📄 <i>Array of action map names controlled by this context.</i></param>
        void RegisterContext(
            InputContextHandle handle,
            params string[]    mapNames
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // CONTEXT SWITCHING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Activates the specified context and enables all associated action maps in the input pipeline.
        /// </summary>
        /// <param name="handle">🗺️ <i>Handle of the target context to enable.</i></param>
        void EnableContext(InputContextHandle handle);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Deactivates the specified context and disables all associated action maps in the input pipeline.
        /// </summary>
        /// <param name="handle">🗺️ <i>Handle of the target context to disable.</i></param>
        void DisableContext(InputContextHandle handle);
    }
}
