using TKingEngine.Abstractions.Module.Input.Context.Handle;

namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     ⚙️ Manages input contexts as grouped action-map states.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Input contexts group multiple <see cref="IInputActionMap"/> instances
    ///         and allow enabling or disabling them as a single logical unit.
    ///     </para>
    ///
    ///     <para>
    ///         This system is used to model gameplay state transitions such as:
    ///         Gameplay → UI → Menu.
    ///     </para>
    ///
    ///     <para>
    ///         Contexts are additive unless explicitly disabled.
    ///     </para>
    /// </remarks>
    public interface IInputContextService
    {
        // ════════════════════════════════════════════════════════════
        // CONTEXT REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Registers a context controlling multiple action maps.
        /// </summary>
        /// <param name="handle">Context identifier handle.</param>
        /// <param name="mapNames">Names of controlled action maps.</param>
        void RegisterContext(
            InputContextHandle handle,
            params string[] mapNames
        );

        // ════════════════════════════════════════════════════════════
        // CONTEXT SWITCHING
        // ════════════════════════════════════════════════════════════
        /// <summary>⚙️ Enables a context and activates all associated maps.</summary>
        void EnableContext(
            InputContextHandle handle
        );

        /// <summary>⚙️ Disables a context and deactivates all associated maps.</summary>
        void DisableContext(
            InputContextHandle handle
        );
    }
}
