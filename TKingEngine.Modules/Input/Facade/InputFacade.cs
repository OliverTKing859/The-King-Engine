using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.State;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.Action;

using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Input.Action.Handle;
using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Map.Handle;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Modules.Input.ActionMap.Set.Manager;

namespace TKingEngine.Modules.Input.Facade
{
    /// <summary>
    ///     🧰 <b>High-level input facade</b> providing action queries,
    ///     action map registration, input context management, and direct
    ///     runtime access to mouse and scroll state.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧭 Acts as the primary runtime access layer between consumers of the
    ///         input subsystem and its internal registry, context manager, and state
    ///         services.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 The facade provides the following responsibilities:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>📜 <i>Creates action maps and registers actions through the input registry.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🗺️ <i>Provides a fluent binding entry point for assigning input sources to actions.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🧭 <i>Registers and activates input map-set contexts.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🔍 <i>Resolves action instances and exposes their runtime trigger states through handles.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🖱️ <i>Provides direct access to current mouse position, mouse movement, and scroll state.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🧹 <i>Releases facade-owned lookup cache state during disposal.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🖱️ Mouse position, mouse delta, and scroll delta are obtained directly
    ///         from the shared <see cref="IInputState"/> rather than through action
    ///         evaluation.
    ///     </para>
    ///
    ///     <para>
    ///         🔍 Handle-based action queries resolve actions through an internal
    ///         cache and fall back to <see cref="IInputRegistry"/> when an action
    ///         has not yet been cached.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInputFacade"/>
    ///         <seealso cref="IInput"/>
    ///         <seealso cref="IInputRegisterMap"/>
    ///         <seealso cref="IInputRegistry"/>
    ///         <seealso cref="IInputMapSetManager"/>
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
        /// <summary>📚 <i>Registry responsible for action map and action registration and lookup.</i></summary>
        private readonly IInputRegistry          _registry;

        /// <summary>🧭 <i>Manager responsible for input context registration and activation.</i></summary>
        private readonly IInputMapSetManager _contextManager;
        /// <summary>📦 <i>Shared input state containing real-time mouse and scroll information.</i></summary>
        private readonly IInputState             _state;
        private System.Action? _nativeMouseDeltaReset;
        private IEngineThreadingContext? _threading;
        public WindowId WindowId { get; private set; }

        /// <summary>📦 <i>Local cache storing resolved action instances by their input handles.</i></summary>
        private readonly Dictionary<InputActionHandle, IInputAction> _handleCache = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputFacade"/> class
        ///     with the services required for high-level input access.
        /// </summary>
        /// <param name="registry">📚 <i>Registry responsible for action maps, actions, and input bindings.</i></param>
        /// <param name="contextManager">🧭 <i>Manager responsible for input context registration and activation.</i></param>
        /// <param name="state">📦 <i>Shared input state containing real-time pointer and scroll data.</i></param>
        public InputFacade(
            IInputRegistry      registry,
            IInputMapSetManager contextManager,
            IInputState         state
            )
        {
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(contextManager);
            ArgumentNullException.ThrowIfNull(state);

            this._registry       = registry;
            this._contextManager = contextManager;
            this._state          = state;
        }

        public void Associate(WindowId windowId)
        {
            WindowId = windowId;
        }

        public void BindThreadingContext(IEngineThreadingContext threading)
            => this._threading = threading ?? throw new ArgumentNullException(nameof(threading));

        internal void RequireGameThread()
            => _threading?.RequireRole(ThreadRole.Game);

        internal void BindNativeMouseDeltaReset(System.Action reset)
            => _nativeMouseDeltaReset = reset ?? throw new ArgumentNullException(nameof(reset));

        // ════════════════════════════════════════════════════════════════════════════════
        // MAP REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void CreateMap(string name, int priority = 0)
        {
            RequireGameThread();
            _registry.CreateMap(name, priority);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTION REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         🧩 The returned binding builder retains the selected map and action
        ///         identifiers and delegates subsequent binding operations to the registry.
        ///     </para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     💥 <i>Thrown when the specified input map does not exist.</i>
        /// </exception>
        public IInputBindingBuilder Action(string mapName, string actionName, InputActionType actionType)
        {
            RequireGameThread();
            var map = _registry.GetMap(mapName);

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

        // ════════════════════════════════════════════════════════════════════════════════
        // MAP REGISTRATION ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputRegisterMap Register => this;

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTER MAP-SET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <param name="handle">🧭 <i>Unique handle identifying the input context.</i></param>
        /// <param name="mapNames">🗺️ <i>Names of the action maps associated with this context.</i></param>
        public void RegisterMapSet(InputMapSetHandle handle, params string[] mapNames)
        {
            RequireGameThread();
            _contextManager.RegisterMapSet(handle, mapNames);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SET ACTION-MAP-SET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SetActionMapSet(InputMapSetHandle handle)
        {
            RequireGameThread();
            _contextManager.SetActiveMapSet(handle);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTION STATE QUERIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(InputActionHandle handle)
            => ResolveAction(handle).JustPressed;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionHeld(InputActionHandle handle)
            => ResolveAction(handle).IsHeld;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionReleased(InputActionHandle handle)
            => ResolveAction(handle).JustReleased;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionDoublePressed(InputActionHandle handle)
            => ResolveAction(handle).IsDoublePressed;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionLongPressed(InputActionHandle handle)
            => ResolveAction(handle).IsLongPressed;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public double GetActionValue(InputActionHandle handle)
            => ResolveAction(handle).Value;

        // ════════════════════════════════════════════════════════════════════════════════
        // MOUSE STATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Reads directly from the hardware state snapshot without action
        ///     evaluation overhead.
        /// </remarks>
        public Vec2F<double> Position
        {
            get
            {
                RequireGameThread();
                return _state.Mouse.MousePosition;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Reflects the accumulated mouse movement during the current frame step.
        /// </remarks>
        public Vec2F<double> MouseDelta
        {
            get
            {
                RequireGameThread();
                return _state.Mouse.MouseDelta;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void MouseDeltaControl()
        {
            RequireGameThread();
            _state.Mouse.MouseResetDelta();
            _nativeMouseDeltaReset?.Invoke();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SCROLL STATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Retrieves the raw 2D scroll vector accumulated during the active frame.
        /// </remarks>
        public Vec2F<double> ScrollDelta
        {
            get
            {
                RequireGameThread();
                return _state.Mouse.ScrollDelta;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         📦 Registered action maps and actions are not disposed by the facade.
        ///         Their lifetime remains managed by <see cref="IInputRegistry"/>.
        ///     </para>
        /// </remarks>
        public void Dispose()
            => _handleCache.Clear();

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER | CACHE RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Resolves an input action from its handle using the local cache
        ///     before querying the input registry.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         📦 Successfully resolved actions are stored in the local cache
        ///         for subsequent lookups using the same handle.
        ///     </para>
        /// </remarks>
        /// <param name="handle">🔍 <i>Handle identifying the action to resolve.</i></param>
        /// <returns>🔍 <i>The resolved input action, or <see langword="null"/> when no matching action exists.</i></returns>
        private IInputAction ResolveAction(InputActionHandle handle)
        {
            RequireGameThread();

            if (_handleCache.TryGetValue(handle, out var cached))
                return cached;

            var action = _registry.GetAction(
                handle.Map,
                handle.Action
            );

            _handleCache[handle] = action;

            return action;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER CLASS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧰 Internal binding builder that delegates input source registration
        ///     to the owning <see cref="InputFacade"/>.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         🧩 The builder retains the target map and action names established
        ///         by <see cref="InputFacade.Action"/> and uses them for subsequent
        ///         binding operations.
        ///     </para>
        /// </remarks>
        private sealed class BindingBuilder : IInputBindingBuilder
        {
            /// <summary>🧰 <i>Owning input facade used to access the input registry.</i></summary>
            private readonly InputFacade _facade;

            /// <summary>📄 <i>Name of the target input map.</i></summary>
            private readonly string _mapName;
            /// <summary>📄 <i>Name of the target input action.</i></summary>
            private readonly string _actionName;
            
            // ════════════════════════════════════════════════════════════════════════════════
            // CONSTRUCTOR
            // ════════════════════════════════════════════════════════════════════════════════
            /// <summary>
            ///     🐣 Initializes a new instance of the <see cref="BindingBuilder"/> class
            ///     for a specific input map and action.
            /// </summary>
            /// <param name="facade">🧰 <i>Owning input facade used for binding delegation.</i></param>
            /// <param name="mapName">📄 <i>Name of the input map receiving the binding.</i></param>
            /// <param name="actionName">📄 <i>Name of the action receiving the binding.</i></param>
            public BindingBuilder(
                InputFacade facade,
                string      mapName,
                string      actionName)
            {
                ArgumentNullException.ThrowIfNull(facade);
                ArgumentException.ThrowIfNullOrWhiteSpace(mapName);
                ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

                this._facade     = facade;
                this._mapName    = mapName;
                this._actionName = actionName;
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // KEYBOARD
            // ════════════════════════════════════════════════════════════════════════════════
            /// <inheritdoc />
            /// <param name="keys">⌨️ <i>Keyboard keys to associate with the action.</i></param>
            /// <returns>🧰 <i>This binding builder for continued binding configuration.</i></returns>
            public IInputBindingBuilder AddKey(params KeyCode[] keys)
            {
                _facade.RequireGameThread();
                _facade._registry.AddKey(
                    _mapName,
                    _actionName,
                    keys
                );

                return this;
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // MOUSE
            // ════════════════════════════════════════════════════════════════════════════════
            /// <inheritdoc />
            /// <param name="buttons">🖱️ <i>Mouse buttons to associate with the action.</i></param>
            /// <returns>🧰 <i>This binding builder for continued binding configuration.</i></returns>
            public IInputBindingBuilder AddMouse(params MouseButton[] buttons)
            {
                _facade.RequireGameThread();
                _facade._registry.AddMouse(
                    _mapName,
                    _actionName,
                    buttons
                );

                return this;
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // GAMEPAD
            // ════════════════════════════════════════════════════════════════════════════════
            /// <inheritdoc />
            /// <param name="buttons">🎮 <i>Gamepad buttons to associate with the action.</i></param>
            /// <returns>🧰 <i>This binding builder for continued binding configuration.</i></returns>
            public IInputBindingBuilder AddGamepad(params GamepadButton[] buttons)
            {
                _facade.RequireGameThread();
                _facade._registry.AddGamepad(
                    _mapName,
                    _actionName,
                    buttons
                );

                return this;
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // AXIS
            // ════════════════════════════════════════════════════════════════════════════════
            /// <inheritdoc />
            public IInputBindingBuilder AddAxis(GamepadAxis axis)
            {
                _facade.RequireGameThread();
                _facade._registry.AddAxis(
                    _mapName,
                    _actionName,
                    axis
                );

                return this;
            }
        }
    }
}
