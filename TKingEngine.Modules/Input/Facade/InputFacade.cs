using TKingEngine.Abstractions.Module.Input.Action;
using TKingEngine.Abstractions.Module.Input.Action.Handle;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Context.Handle;

using TKingEngine.Modules.Input.Actions;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Input.Facade
{
    /// <summary>
    ///     🧰 High-level facade providing input queries, context management, and runtime input services.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the primary entry point for runtime systems to query action states,
    ///         delegate active input context management, and fetch real-time mouse/scroll delta data.
    ///     </para>
    ///
    ///     <para>
    ///         The main responsibilities of this facade are grouped as follows:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🔍 <i>Handle-based action state queries.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🗺️ <i>Action map lookup and registration delegates.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🧭 <i>Context switching and layer activation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🖱️ <i>Direct real-time hardware state access (mouse position and scroll delta).</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Mouse movement and scroll vectors are retrieved directly from <see cref="InputState"/>
    ///         without passing through the action analyzer pipeline for maximum efficiency.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInput"/>
    ///         <seealso cref="InputRegistry"/>
    ///         <seealso cref="InputContextManager"/>
    ///         <seealso cref="InputState"/>
    ///     </para>
    /// </remarks>
    public sealed class InputFacade :
        IInput,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📚 <i>Central registry holding registered action maps and actions.</i></summary>
        private readonly InputRegistry       registry;
        /// <summary>🧭 <i>Manager responsible for context lifetime and map activation.</i></summary>
        private readonly InputContextManager contextManager;
        /// <summary>📦 <i>Real-time snapshot container for hardware mouse and scroll state.</i></summary>
        private readonly InputState          state;

        /// <summary>🛠️ <i>Backend reset control for clearing hardware mouse deltas.</i></summary>
        private IInputMouseDeltaResetControl? deltaControl;

        /// <summary>📦 <i>Local allocation-free cache for handle-to-action lookups.</i></summary>
        private readonly Dictionary<InputActionHandle, InputAction> handleCache = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputFacade"/> class
        ///     with required registry, context, and state instances.
        /// </summary>
        /// <param name="registry">📚 <i>Registry managing action maps and action lookups.</i></param>
        /// <param name="contextManager">🧭 <i>Manager controlling context activation and binding.</i></param>
        /// <param name="state">📦 <i>Shared hardware state containing raw pointer and scroll inputs.</i></param>
        public InputFacade(
            InputRegistry       registry,
            InputContextManager contextManager,
            InputState          state
            )
        {
            this.registry       = registry;
            this.contextManager = contextManager;
            this.state          = state;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONTEXT SYSTEM
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers an input context and binds it to a set of target action maps.
        /// </summary>
        /// <param name="handle">🧭 <i>Unique handle identifying the input context.</i></param>
        /// <param name="mapNames">🗺️ <i>Names of the action maps associated with this context.</i></param>
        public void RegisterContext(
            InputContextHandle handle,
            params string[]    mapNames
            )
        {
            contextManager.RegisterContext(
                handle,
                mapNames
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔼 Enables an input context to evaluate its associated action maps.
        /// </summary>
        /// <param name="handle">🧭 <i>Handle of the target context to activate.</i></param>
        public void EnableContext(InputContextHandle handle)
            => contextManager.EnableContext(handle);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Disables an active input context from evaluating its action maps.
        /// </summary>
        /// <param name="handle">🧭 <i>Handle of the target context to deactivate.</i></param>
        public void DisableContext(InputContextHandle handle)
            => contextManager.DisableContext(handle);


        // ════════════════════════════════════════════════════════════════════════════════
        // CACHE RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 <i>Resolves an action instance by handle using an internal cache and falls back to the registry when necessary.</i>
        /// </summary>
        private InputAction? ResolveAction(InputActionHandle handle)
        {
            if (handleCache.TryGetValue(
                        handle,
                out var cached
                ))

                return cached;

            var action = registry.GetAction(
                handle.Map,
                handle.Action
            );

            if (action != null)
                handleCache[handle] = action;

            return action;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FACADE - MAPS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates and registers a new input action map with a specified evaluation priority.
        /// </summary>
        /// <param name="name">📄 <i>Unique identifier for the action map.</i></param>
        /// <param name="priority">📊 <i>Evaluation priority order relative to other maps.</i></param>
        /// <returns>🤝 <i>The newly created input action map contract.</i></returns>
        public IInputActionMap CreateMap(
            string name,
            int    priority = 0
            )
            => registry.CreateMap(
                name,
                priority
            );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Retrieves a registered input action map by its name.
        /// </summary>
        /// <param name="name">📄 <i>Unique name of the target action map.</i></param>
        /// <returns>🤝 <i>The matching action map, or <c>null</c> if not registered.</i></returns>
        public IInputActionMap? GetMap(string name)
            => registry.GetMap(name);

        // ════════════════════════════════════════════════════════════════════════════════
        // FACADE – HANDLE BASED (preferred)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(InputActionHandle handle)
            => ResolveAction(handle)?.JustPressed
            == true;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionHeld(InputActionHandle handle)
            => ResolveAction(handle)?.IsHeld
            == true;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionReleased(InputActionHandle handle)
            => ResolveAction(handle)?.JustReleased
            == true;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionDoublePressed(InputActionHandle handle)
            => ResolveAction(handle)?.IsDoublePressed
            == true;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionLongPressed(InputActionHandle handle)
            => ResolveAction(handle)?.IsLongPressed
            == true;


        // ════════════════════════════════════════════════════════════════════════════════
        // MOUSE STATE (Real-time mouse position / delta)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Reads directly from the hardware state snapshot without action evaluation overhead.
        /// </remarks>
        public Vec2F<double> Position
            => state.MousePosition;

        /// <inheritdoc />
        /// <remarks>
        ///     Reflects the accumulated movement vector during the current frame step.
        /// </remarks>
        public Vec2F<double> MouseDelta
            => state.MouseDelta;

        // ════════════════════════════════════════════════════════════════════════════════
        // DELTA CONTROL — wired by InputModule after Activate
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔌 Binds the backend reset controller for hardware mouse delta maintenance.
        /// </summary>
        /// <param name="control">🛠️ <i>The backend reset control interface.</i></param>
        public void SetDeltaControl(IInputMouseDeltaResetControl control)
        {
            deltaControl = control;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTMOUSEDELTACONTROL
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void DeltaPositionReset()
            => deltaControl?.DeltaPositionReset();

        // ════════════════════════════════════════════════════════════════════════════════
        // SCROLL STATE (Real-time scroll state)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Retrieves the raw 2D scroll vector accumulated during the active frame.
        /// </remarks>
        public Vec2F<double> ScrollDelta
            => state.ScrollDelta;

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Clears internal handle lookup caches upon service teardown.
        /// </summary>
        /// <remarks>
        ///     Does not dispose registered action maps, as their lifetime is managed by the registry.
        ///     Releases only local runtime caches.
        /// </remarks>
        public void Dispose()
        {
            handleCache.Clear();
        }
    }
}
