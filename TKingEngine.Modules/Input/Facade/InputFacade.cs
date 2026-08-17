using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.Map.Service;
using TKingEngine.Modules.Input.State;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.Action;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Input.Action.Handle;
using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Context.Handle;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;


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
    ///     </para>
    /// </remarks>
    internal sealed class InputFacade :
        IInputFacade,
        IInput,
        IInputRegisterMap,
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

        public void CreateMap(string name, int priority = 0)
            => registry.CreateMap(name, priority);

        public IInputBindingBuilder Action(string mapName, string actionName, InputActionType actionType)
        {
            var map = registry.GetMap(mapName);

            if (map == null)
            {
                throw new InvalidOperationException(
                    $"Input map '{mapName}' does not exist."
                );
            }

            map.Register(actionName, actionType);

            return new BindingBuilder(
                this,
                mapName,
                actionName
            );
        }

        public IInputRegisterMap Register => this;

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

        public void MouseDeltaControl()
            => state.Mouse.MouseResetDelta();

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

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER CLASS
        // ════════════════════════════════════════════════════════════════════════════════
        private sealed class BindingBuilder : IInputBindingBuilder
        {
            private readonly InputFacade facade;

            private readonly string mapName;
            private readonly string actionName;

            public BindingBuilder(
                InputFacade facade,
                string      mapName,
                string      actionName)
            {
                this.facade     = facade;
                this.mapName    = mapName;
                this.actionName = actionName;
            }

            public IInputBindingBuilder AddKey(params KeyCode[] keys)
            {
                facade.registry.AddKey(
                    mapName,
                    actionName,
                    keys
                );

                return this;
            }

            public IInputBindingBuilder AddMouse(params MouseButton[] buttons)
            {
                facade.registry.AddMouse(
                    mapName,
                    actionName,
                    buttons
                );

                return this;
            }

            public IInputBindingBuilder AddGamepad(params GamepadButton[] buttons)
            {
                facade.registry.AddGamepad(
                    mapName,
                    actionName,
                    buttons
                );

                return this;
            }

            public IInputBindingBuilder AddAxis(GamepadAxis axis)
            {
                facade.registry.AddAxis(
                    mapName,
                    actionName,
                    axis
                );

                return this;
            }
        }
    }
}
