using TKingEngine.Abstractions.Module.Input.Action;
using TKingEngine.Abstractions.Module.Input.Action.Handle;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Context.Handle;

using TKingEngine.Modules.Input.Actions;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Registry;

namespace TKingEngine.Modules.Input.Facade
{
    /// <summary>
    ///     🧠 Provides a high-level query and control facade for the input system.
    /// </summary>
    /// <remarks>
    ///     This service exposes:
    ///
    ///     - Input action queries (handle + string based)
    ///     - Action map access (via <see cref="InputRegistry"/>)
    ///     - Context control via <see cref="InputContextManager"/>
    ///
    ///     It acts as the main API layer for gameplay systems and replaces
    ///     direct access to the registry or context system.
    /// </remarks>
    internal sealed class InputFacade :
        IInput,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 📚 Engine Input Registry
        private readonly InputRegistry       registry;
        // ═══ 🧭 Engine Input Context
        private readonly InputContextManager contextManager;

        // ═══ 📦 Handle-based cache – keyed by InputActionHandle (struct, no string alloc per lookup)
        private readonly Dictionary<InputActionHandle, InputAction> handleCache = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Initializes a new instance of the <see cref="InputFacade"/> class.
        /// </summary>
        /// <param name="registry">📚 Engine input registry used for action map and action lookup.</param>
        /// <param name="contextManager">🧭 Input context manager responsible for context activation and deactivation.</param>
        public InputFacade(
            InputRegistry       registry,
            InputContextManager contextManager
            )
        {
            this.registry       = registry;
            this.contextManager = contextManager;
        }

        // ════════════════════════════════════════════════════════════
        // CONTEXT SYSTEM
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧭 Registers an input context and associates it with one or more input maps.
        /// </summary>
        /// <param name="handle">Unique handle identifying the context.</param>
        /// <param name="mapNames">Names of the input maps that belong to the context.</param>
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

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Enables the specified input context.
        /// </summary>
        /// <param name="handle">Handle of the context to activate.</param>
        public void EnableContext(
            InputContextHandle handle
            )
            => contextManager.EnableContext(
                handle
            );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Disables the specified input context.
        /// </summary>
        /// <param name="handle">Handle of the context to deactivate.</param>
        public void DisableContext(
            InputContextHandle handle
            )
            => contextManager.DisableContext(
                handle
            );


        // ════════════════════════════════════════════════════════════
        // CACHE RESOLVER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Resolves an action by handle (cached lookup).
        ///     Results are cached permanently – InputAction instances are stable.
        /// </summary>
        private InputAction? ResolveAction(
            InputActionHandle handle
            )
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

        // ════════════════════════════════════════════════════════════
        // FACADE - MAPS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates a new input action map inside the registry.
        /// </summary>
        /// <param name="name">📄 Unique name of the input action map.</param>
        /// <param name="priority">⚙️ Execution priority used for input evaluation order.</param>
        /// <returns>📚 Newly created input action map instance.</returns>
        public IInputActionMap CreateMap(
            string name,
            int priority = 0
            )
            => registry.CreateMap(
                name,
                priority
            );

        /// <summary>
        ///     📜 Retrieves an existing input action map by name.
        /// </summary>
        /// <param name="name">📄 Name of the input action map.</param>
        /// <returns>📚 The requested input action map, or <c>null</c> if it does not exist.</returns>
        public IInputActionMap? GetMap(
            string name
            )
            => registry.GetMap(
                name
            );

        // ════════════════════════════════════════════════════════════
        // FACADE – HANDLE BASED (preferred)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(
            InputActionHandle handle
            )
            => ResolveAction(handle)?.JustPressed
            == true;

        /// <inheritdoc />
        public bool IsActionHeld(
            InputActionHandle handle
            )
            => ResolveAction(handle)?.IsHeld
            == true;

        /// <inheritdoc />
        public bool IsActionReleased(
            InputActionHandle handle
            )
            => ResolveAction(handle)?.JustReleased
            == true;

        /// <inheritdoc />
        public bool IsActionDoublePressed(
            InputActionHandle handle
            )
            => ResolveAction(handle)?.IsDoublePressed
            == true;

        /// <inheritdoc />
        public bool IsActionLongPressed(
            InputActionHandle handle
            )
            => ResolveAction(handle)?.IsLongPressed
            == true;

        /// <summary>
        ///     🧹 Releases cached input action references used by the query service.
        /// </summary>
        /// <remarks>
        ///     Input actions themselves are owned by the registry and are not disposed.
        ///     Only local lookup caches are cleared.
        /// </remarks>
        public void Dispose()
        {
            handleCache.Clear();
        }
    }
}
