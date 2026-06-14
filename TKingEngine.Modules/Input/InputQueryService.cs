using TKingEngine.Abstractions.Input;
using TKingEngine.Abstractions.Input.Action;
using TKingEngine.Abstractions.Input.Action.Handle;
using TKingEngine.Abstractions.Input.Context.Handle;

using TKingEngine.Modules.Input.Actions;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Registry;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// Provides a high-level query and control facade for the input system.
    /// </summary>
    /// <remarks>
    /// This service exposes:
    ///
    /// - Input action queries (handle + string based)
    /// - Action map access (via <see cref="InputRegistry"/>)
    /// - Context control via <see cref="InputContextManager"/>
    ///
    /// It acts as the main API layer for gameplay systems and replaces
    /// direct access to the registry or context system.
    /// </remarks>
    public sealed class InputQueryService : IInput, IInputRegistry, IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Engine Input Registry
        private readonly InputRegistry       registry;
        // ═══ Engine Input Context
        private readonly InputContextManager contextManager;

        // ═══ Handle-based cache – keyed by InputActionHandle (struct, no string alloc per lookup)
        private readonly Dictionary<InputActionHandle, InputAction> handleCache = new();

        // ═══ String-based cache – fallback for tooling / dynamic bindings
        // private readonly Dictionary<(string map, string action), InputAction> stringCache = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputQueryService"/> class.
        /// </summary>
        /// <param name="registry">
        /// Engine input registry used for action map and action lookup.
        /// </param>
        /// <param name="contextManager">
        /// Input context manager responsible for context activation and deactivation.
        /// </param>
        public InputQueryService(
            InputRegistry registry,
            InputContextManager contextManager
            )
        {
            this.registry = registry;
            this.contextManager = contextManager;
        }

        // ════════════════════════════════════════════════════════════
        // CONTEXT SYSTEM
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers an input context and associates it with one or more input maps.
        /// </summary>
        /// <param name="handle">
        /// Unique handle identifying the context.
        /// </param>
        /// <param name="mapNames">
        /// Names of the input maps that belong to the context.
        /// </param>
        public void RegisterContext(
            InputContextHandle handle,
            params string[] mapNames)
        {
            contextManager.RegisterContext(handle, mapNames);
        }

        /// <summary>
        /// Enables the specified input context.
        /// </summary>
        /// <param name="handle">
        /// Handle of the context to activate.
        /// </param>
        public void EnableContext(InputContextHandle handle)
            => contextManager.EnableContext(handle);

        /// <summary>
        /// Disables the specified input context.
        /// </summary>
        /// <param name="handle">
        /// Handle of the context to deactivate.
        /// </param>
        public void DisableContext(InputContextHandle handle)
            => contextManager.DisableContext(handle);

        // ════════════════════════════════════════════════════════════
        // FACADE - INPUT MAPS
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputActionMap CreateMap(string name, int priority = 0)
            => registry.CreateMap(name, priority);

        /// <inheritdoc />
        public IInputActionMap? GetMap(string name)
            => registry.GetMap(name);

        // ════════════════════════════════════════════════════════════
        // CACHE RESOLVER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Resolves an action by handle.
        /// Results are cached permanently – InputAction instances are stable.
        /// </summary>
        private InputAction? ResolveAction(InputActionHandle handle)
        {
            if (handleCache.TryGetValue(handle, out var cached))
                return cached;

            var action = registry.GetAction(handle.Map, handle.Action);

            if (action != null)
                handleCache[handle] = action;

            return action;
        }

        /*
        /// <summary>
        /// Resolves an action by string map and action name.
        /// Prefer handle-based overload in gameplay code.
        /// </summary>
        private InputAction? ResolveAction(string mapName, string actionName)
        {
            var key = (mapName, actionName);

            if (stringCache.TryGetValue(key, out var cached))
                return cached;

            var action = registry.GetAction(mapName, actionName);

            if (action != null)
                stringCache[key] = action;

            return action;
        }
        */

        // ════════════════════════════════════════════════════════════
        // FACADE – HANDLE BASED (preferred)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(InputActionHandle handle)
            => ResolveAction(handle)?.JustPressed == true;

        /// <inheritdoc />
        public bool IsActionHeld(InputActionHandle handle)
            => ResolveAction(handle)?.IsHeld == true;

        /// <inheritdoc />
        public bool IsActionReleased(InputActionHandle handle)
            => ResolveAction(handle)?.JustReleased == true;

        /// <inheritdoc />
        public bool IsActionDoublePressed(InputActionHandle handle)
            => ResolveAction(handle)?.IsDoublePressed == true;

        /// <inheritdoc />
        public bool IsActionLongPressed(InputActionHandle handle)
            => ResolveAction(handle)?.IsLongPressed == true;

        /*
        // ════════════════════════════════════════════════════════════
        // FACADE – STRING BASED (fallback / tooling)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.JustPressed == true;

        /// <inheritdoc />
        public bool IsActionHeld(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.IsHeld == true;

        /// <inheritdoc />
        public bool IsActionReleased(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.JustReleased == true;

        /// <inheritdoc />
        public bool IsActionDoublePressed(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.IsDoublePressed == true;

        /// <inheritdoc />
        public bool IsActionLongPressed(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.IsLongPressed == true;
        */

        /// <summary>
        /// Releases cached input action references used by the query service.
        /// </summary>
        /// <remarks>
        /// Input actions themselves are owned by the registry and are not disposed.
        /// Only local lookup caches are cleared.
        /// </remarks>
        public void Dispose()
        {
            handleCache.Clear();
            //stringCache.Clear();
        }
    }
}
