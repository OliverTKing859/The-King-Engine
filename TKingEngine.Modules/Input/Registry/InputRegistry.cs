using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;

using TKingEngine.Modules.Input.Action;
using TKingEngine.Modules.Input.ActionMap;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Map;

namespace TKingEngine.Modules.Input.Registry
{
    /// <summary>
    ///     🧱 <b>Central input registry</b> responsible for managing registered
    ///     input action maps, their actions and bindings, evaluation priority,
    ///     active map context, and runtime input processing.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🗺️ The registry stores input action maps by their unique identifiers
    ///         and maintains a cached evaluation order based on map priority and
    ///         deterministic creation order.
    ///     </para>
    ///
    ///     <para>
    ///         🎯 Actions are registered and resolved through their owning action
    ///         map, while keyboard, mouse, gamepad, and gamepad-axis bindings are
    ///         forwarded to the corresponding <see cref="IInputAction"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🗺️ A map whitelist restricts runtime processing to explicitly
    ///         registered maps. During <see cref="Process"/>, maps are evaluated
    ///         according to their priority order and processing stops when a map
    ///         reports a successful evaluation.
    ///     </para>
    ///
    ///     <para>
    ///         📋 The registry maintains the following internal state:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><b>Action Maps</b></term>
    ///                 <description>📚 <i>Registered input action maps indexed by identifier.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><b>Sorted Maps</b></term>
    ///                 <description>📦 <i>Cached map collection ordered for runtime evaluation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><b>Map Whitelist</b></term>
    ///                 <description>🗺️ <i>Registered map identifiers permitted during input processing.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><b>Dirty State</b></term>
    ///                 <description>⚙️ <i>Indicates whether the cached evaluation order requires rebuilding.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><b>Creation Counter</b></term>
    ///                 <description>🔢 <i>Monotonic value used to preserve deterministic creation ordering.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Implements:</i>
    ///         <see cref="IInputRegistry"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputRegistry : IInputRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger used for registry diagnostics and state changes.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📑 <i>Logging category assigned to input registry messages.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier used for registry messages.</i></summary>
        private static readonly string      LogContext  = "Registry";

        /// <summary>
        ///     📚 <i>Dictionary storing registered input action maps by their identifiers.</i>
        /// </summary>
        /// <remarks>
        ///     Map identifiers use ordinal string comparison because they represent
        ///     technical engine identifiers rather than user-facing textual values.
        /// </remarks>
        private readonly Dictionary<string, IInputActionMap> maps         = new(StringComparer.Ordinal);
        /// <summary>📦 <i>Cached collection of registered action maps ordered for runtime evaluation.</i></summary>
        private readonly List<IInputActionMap>               sortedMaps   = new();
        /// <summary>📋 <i>Set of action map identifiers permitted to participate in the current input evaluation.</i></summary>
        private readonly HashSet<string>                     mapWhitelist = new(StringComparer.Ordinal);

        /// <summary>🚩 <i>Indicates whether the cached action map evaluation order requires rebuilding.</i></summary>
        private bool  dirty = true;
        /// <summary>🔢 <i>Monotonic counter used to preserve deterministic action map creation order.</i></summary>
        private ulong creationCounter;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new <see cref="InputRegistry"/> with the required logging service.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logger used for registry diagnostics and state reporting.</i></param>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="logger"/> is <c>null</c>.
        /// </exception>
        public InputRegistry(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         If a map with the specified identifier is already registered,
        ///         the existing instance is returned and no new map is created.
        ///     </para>
        ///
        ///     <para>
        ///         Creating a new map invalidates the cached map evaluation order.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="name"/> is null, empty, or consists only of whitespace.
        /// </exception>
        public IInputActionMap CreateMap(
            string name,
            int    priority = 0
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            if (maps.TryGetValue(name, out var existingMap))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Map '{name}' already exists."
                );

                return existingMap;
            }

            var map = new InputActionMap(
                name,
                priority,
                creationCounter++,
                logger
            );

            maps.Add(name, map);

            dirty = true;

            logger.Debug(
                LogCategory,
                LogContext,
                $"Map '{name}' created with priority {priority}."
            );

            return map;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="name"/> is null, empty, or consists only of whitespace.
        /// </exception>
        public IInputActionMap GetMap(string name)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            return maps.TryGetValue(name, out var map)
                ? map
                : null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTER ACTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputAction RegisterAction(
            string          mapName,
            string          actionName,
            InputActionType actionType
            )
        {
            var map = GetRequiredMap(mapName);

            return map.Register(
                actionName,
                actionType
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GET ACTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     ⚠️ This operation is intended as a registry lookup convenience and
        ///     should not be repeatedly performed in hot-loop gameplay code when a
        ///     direct action reference can be retained.
        /// </remarks>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="mapName"/> or <paramref name="actionName"/>
        ///     is null, empty, or consists only of whitespace.
        /// </exception>
        public IInputAction GetAction(
            string mapName,
            string actionName
        )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            var map = GetMap(mapName);

            return map.GetAction(actionName);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // KEYBOARD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the specified input action does not exist.
        /// </exception>
        public void AddKey(
            string           mapName,
            string           actionName,
            params KeyCode[] keys
            )
        {
            var action = GetRequiredAction(
                mapName,
                actionName
            );

            action.AddKey(keys);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MOUSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the specified input action does not exist.
        /// </exception>
        public void AddMouse(
            string               mapName,
            string               actionName,
            params MouseButton[] buttons
            )
        {
            var action = GetRequiredAction(
                mapName,
                actionName
            );

            action.AddMouse(buttons);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GAMEPAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the specified input action does not exist.
        /// </exception>
        public void AddGamepad(
            string                 mapName,
            string                 actionName,
            params GamepadButton[] buttons
            )
        {
            var action = GetRequiredAction(
                mapName,
                actionName
            );

            action.AddGamepad(buttons);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // AXIS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the specified input action does not exist.
        /// </exception>
        public void AddAxis(
            string      mapName,
            string      actionName,
            GamepadAxis axis
            )
        {
            var action = GetRequiredAction(
                mapName,
                actionName
            );

            action.AddAxis(axis);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SET WHITELIST
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         Every identifier in <paramref name="mapNames"/> must refer to an
        ///         existing action map.
        ///     </para>
        ///
        ///     <para>
        ///         An unknown map identifier causes the operation to fail rather than
        ///         adding an invalid entry to the whitelist.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="mapNames"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        ///     Thrown when a map identifier is null, empty, or consists only of whitespace.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when a specified map identifier is not registered.
        /// </exception>
        public void SetMapWhitelist(IReadOnlyList<string> mapNames)
        {
            ArgumentNullException.ThrowIfNull(mapNames);

            mapWhitelist.Clear();

            for (int i = 0; i < mapNames.Count; i++)
            {
                var mapName = mapNames[i];

                ArgumentException.ThrowIfNullOrWhiteSpace(mapName);

                if (!maps.ContainsKey(mapName))
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"Cannot add unknown map '{mapName}' to input whitelist."
                    );

                    throw new InvalidOperationException(
                        $"Cannot add unknown map '{mapName}' to input whitelist."
                    );
                }

                mapWhitelist.Add(mapName);
            }

            logger.Debug(
                LogCategory,
                LogContext,
                $"Input map whitelist updated: [{string.Join(", ", mapWhitelist)}]"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROCESS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         Maps are evaluated according to their cached priority ordering
        ///         and only maps contained in the current whitelist participate.
        ///     </para>
        ///
        ///     <para>
        ///         Evaluation stops after the first map reports a successful
        ///         evaluation.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="analyzer"/> is <c>null</c>.
        /// </exception>
        public void Process(IInputAnalyzer analyzer)
        {
            ArgumentNullException.ThrowIfNull(analyzer);

            if (dirty)
                RebuildSortedMaps();

            for (int i = 0; i < sortedMaps.Count; i++)
            {
                var map = sortedMaps[i];

                if (!mapWhitelist.Contains(map.Name))
                    continue;

                if (map.Evaluate(analyzer))
                    break;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CLEAR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         All registered action maps are destroyed before the registry
        ///         collections are cleared.
        ///     </para>
        ///
        ///     <para>
        ///         The sorted map cache and map whitelist are also emptied, leaving
        ///         the registry without registered input maps.
        ///     </para>
        /// </remarks>
        public void Clear()
        {
            foreach (var map in maps.Values)
                map.Destroy();

            maps.Clear();
            sortedMaps.Clear();
            mapWhitelist.Clear();

            dirty = false;

            logger.Debug(
                LogCategory,
                LogContext,
                "All input maps cleared."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Resolves a registered input action map and requires it to exist.
        /// </summary>
        /// <param name="mapName">📄 <i>Identifier of the required action map.</i></param>
        /// <returns>
        ///     The registered <see cref="IInputActionMap"/> instance.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the specified input action map does not exist.
        /// </exception>
        private IInputActionMap GetRequiredMap(string mapName)
        {
            var map = GetMap(mapName);

            if (map is null)
            {
                throw new InvalidOperationException(
                    $"Input map '{mapName}' does not exist."
                );
            }

            return map;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Resolves a registered input action and requires it to exist within the specified map.
        /// </summary>
        /// <param name="mapName">📄 <i>Identifier of the action map containing the action.</i></param>
        /// <param name="actionName">📄 <i>Identifier of the required input action.</i></param>
        /// <returns>
        ///     The registered <see cref="IInputAction"/> instance.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the specified input action does not exist in the action map.
        /// </exception>
        private IInputAction GetRequiredAction(
            string mapName,
            string actionName
        )
        {
            var action = GetAction(
                mapName,
                actionName
            );

            if (action is null)
            {
                throw new InvalidOperationException(
                    $"Input action '{actionName}' does not exist in map '{mapName}'."
                );
            }

            return action;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📊 Rebuilds the cached action map evaluation order from the registered maps.
        /// </summary>
        /// <remarks>
        ///     Maps are ordered by descending <see cref="IInputActionMap.Priority"/>.
        ///     Maps with equal priority retain deterministic ordering through their
        ///     <see cref="IInputActionMap.CreationIndex"/> values.
        /// </remarks>
        private void RebuildSortedMaps()
        {
            sortedMaps.Clear();

            sortedMaps.AddRange(maps.Values);

            sortedMaps.Sort(
                static (a, b) =>
                {
                    int priorityCompare =
                        b.Priority.CompareTo(a.Priority);

                    if (priorityCompare != 0)
                        return priorityCompare;

                    return a.CreationIndex.CompareTo(
                        b.CreationIndex
                    );
                }
            );

            dirty = false;
        }
    }
}
