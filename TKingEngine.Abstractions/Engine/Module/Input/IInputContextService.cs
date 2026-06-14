using TKingEngine.Abstractions.Engine.Module.Input.Context.Handle;

namespace TKingEngine.Abstractions.Engine.Module.Input
{
    /// <summary>
    /// Provides registration and runtime control for input contexts.
    /// </summary>
    /// <remarks>
    /// Input contexts group multiple <see cref="IInputActionMap"/> instances
    /// and allow enabling or disabling them as a single logical unit.
    /// 
    /// This service is part of the engine input layer and is used to
    /// manage gameplay state transitions (e.g. Gameplay → UI → Menu).
    /// </remarks>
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
        void RegisterContext(InputContextHandle handle, params string[] mapNames);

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
