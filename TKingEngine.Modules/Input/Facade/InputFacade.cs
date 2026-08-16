using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.Map.Service;
using TKingEngine.Modules.Input.State;
using TKingEngine.Modules.Input.Registry;

using TKingEngine.API.Input.Action.Handle;
using TKingEngine.API.Input.Context.Handle;
using TKingEngine.Modules.Input.Action;
using TKingEngine.Modules.Input.ActionMap;
using TKingEngine.API.Input;


namespace TKingEngine.Modules.Input.Facade
{
    /// <summary>
    ///     🧰 High-level facade providing input queries, context management,
    ///     and runtime input services.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the primary entry point for runtime systems to query action states,
    ///         delegate active input context management, and access real-time mouse
    ///         and scroll input data.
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
    ///                 <description>🖱️ <i>Direct real-time mouse state access.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🎯 <i>Mouse delta control for cursor-oriented systems.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Mouse movement and scroll vectors are retrieved directly from
    ///         <see cref="InputState"/> without passing through the action analyzer
    ///         pipeline.
    ///     </para>
    ///
    ///     <para>
    ///         Mouse control operations are delegated through
    ///         <see cref="IInputMouseReset"/> without exposing the underlying
    ///         hardware backend to consumers of this facade.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInput"/>
    ///         <seealso cref="IInputRegistry"/>
    ///         <seealso cref="IInputMapContextManager"/>
    ///         <seealso cref="IInputState"/>
    ///         <seealso cref="IInputMouseReset"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputFacade :
        IInputFacade,
        IInput,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📚 <i>Central registry holding registered action maps and actions.</i></summary>
        private readonly IInputRegistry          registry;
        /// <summary>🧭 <i>Manager responsible for context lifetime and map activation.</i></summary>
        private readonly IInputMapContextManager contextManager;
        /// <summary>📦 <i>Real-time snapshot container for hardware mouse and scroll state.</i></summary>
        private readonly IInputState             state;

        /// <summary>📦 <i>Local allocation-free cache for handle-to-action lookups.</i></summary>
        private readonly Dictionary<InputActionHandle, IInputAction> handleCache = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputFacade"/> class.
        /// </summary>
        /// <param name="registry">📚 <i>Registry managing action maps and action lookups.</i></param>
        /// <param name="contextManager">🧭 <i>Manager controlling context activation and binding.</i></param>
        /// <param name="state">📦 <i>Shared hardware state containing raw pointer and scroll inputs.</i></param>
        /// <param name="mouseControl">🖱️ <i>Mouse control capability used for delta manipulation.</i></param>
        public InputFacade(
            IInputRegistry          registry,
            IInputMapContextManager contextManager,
            IInputState             state
            )
        {
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(contextManager);
            ArgumentNullException.ThrowIfNull(state);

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
            contextManager.RegisterContext(handle, mapNames);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧭 Activates the specified input context.
        /// </summary>
        /// <param name="handle">🧭 <i>Handle identifying the context to activate.</i></param>
        public void SetContext(InputContextHandle handle)
            => contextManager.SetContext(handle);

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
            => registry.CreateMap(name, priority);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Retrieves a registered input action map by its name.
        /// </summary>
        /// <param name="name">📄 <i>Unique name of the target action map.</i></param>
        /// <returns>🤝 <i>The matching action map, or <c>null</c> if not registered.</i></returns>
        public IInputActionMap GetMap(string name)
            => registry.GetMap(name);

        // ════════════════════════════════════════════════════════════════════════════════
        // FACADE – HANDLE BASED (preferred)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(InputActionHandle handle)
            => ResolveAction(handle)?.JustPressed == true;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionHeld(InputActionHandle handle)
            => ResolveAction(handle)?.IsHeld == true;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionReleased(InputActionHandle handle)
            => ResolveAction(handle)?.JustReleased == true;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionDoublePressed(InputActionHandle handle)
            => ResolveAction(handle)?.IsDoublePressed == true;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionLongPressed(InputActionHandle handle)
            => ResolveAction(handle)?.IsLongPressed == true;

        // ════════════════════════════════════════════════════════════════════════════════
        // MOUSE STATE (Real-time mouse position / delta)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Reads directly from the hardware state snapshot without action
        ///     evaluation overhead.
        /// </remarks>
        public Vec2F<double> Position
            => state.Mouse.MousePosition;

        /// <inheritdoc />
        /// <remarks>
        ///     Reflects the accumulated mouse movement during the current frame step.
        /// </remarks>
        public Vec2F<double> MouseDelta
            => state.Mouse.MouseDelta;

        // ════════════════════════════════════════════════════════════════════════════════
        // SCROLL STATE (Real-time scroll state)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Retrieves the raw 2D scroll vector accumulated during the active frame.
        /// </remarks>
        public Vec2F<double> ScrollDelta
            => state.Mouse.ScrollDelta;

        // ════════════════════════════════════════════════════════════════════════════════
        // MOUSE DELTA CONTROL
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Delegates mouse delta reset handling to the configured mouse control
        ///     capability.
        /// </remarks>
        //public void ResetDelta()
        //    => state.Mouse.ResetDelta();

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

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER | CACHE RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Resolves an action instance by handle using an internal cache
        ///     and falls back to the registry when necessary.
        /// </summary>
        private IInputAction ResolveAction(InputActionHandle handle)
        {
            if (handleCache.TryGetValue(handle, out var cached))
                return cached;

            var action = registry.GetAction(
                handle.Map,
                handle.Action
            );

            if (action != null)
                handleCache[handle] = action;

            return action;
        }
    }
}
