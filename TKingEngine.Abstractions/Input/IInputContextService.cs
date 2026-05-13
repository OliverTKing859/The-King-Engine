using TKingEngine.Abstractions.Input.Context.Handle;

namespace TKingEngine.Abstractions.Input
{
    public interface IInputContextService
    {
        // ════════════════════════════════════════════════════════════
        // CONTEXT REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers a context that controls a set of action maps.
        /// All listed maps are activated/deactivated together when the context
        /// is enabled or disabled via <see cref="IInput.EnableContext"/> /
        /// <see cref="IInput.DisableContext"/>.
        /// </summary>
        /// <param name="handle">Handle identifying this context.</param>
        /// <param name="mapNames">Map names this context controls.</param>
        void RegisterContext(InputContextHandle handle, params string[] mapnames);

        // ════════════════════════════════════════════════════════════
        // CONTEXT SWITCHING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Enables the specified context, activating all its associated maps.
        /// The system is additive – other active contexts are not affected.
        /// </summary>
        /// <param name="handle">The context to enable.</param>
        void EnableContext(InputContextHandle handle);

        /// <summary>
        /// Disables the specified context, deactivating all its associated maps.
        /// </summary>
        /// <param name="handle">The context to disable.</param>
        void DisableContext(InputContextHandle handle);
    }
}
