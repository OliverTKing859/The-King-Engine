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
    ///     Internal central registry responsible for action maps,
    ///     actions, priority ordering and frame processing.
    /// </summary>
    internal sealed class InputRegistry : IInputRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📑 <i>Logging category classification.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier.</i></summary>
        private static readonly string      LogContext  = "Registry";
        
        /// <summary>📚 <i>Dictionary storage mapping action map identifiers to their concrete instances.</i></summary>
        /// <remarks>
        ///     Uses ordinal string comparison because map identifiers are technical engine identifiers
        ///     rather than user-facing textual values.
        /// </remarks>
        private readonly Dictionary<string, IInputActionMap> maps         = new(StringComparer.Ordinal);
        /// <summary>📦 <i>Cached collection of action maps sorted by evaluation priority.</i></summary>
        private readonly List<IInputActionMap>               sortedMaps   = new();
        /// <summary>📋 <i>Whitelist containing the action maps permitted to participate in the current input evaluation state.</i></summary>
        private readonly HashSet<string>                     mapWhitelist = new(StringComparer.Ordinal);
        
        /// <summary>🚩 <i>Indicates whether the sorted map cache requires rebuilding.</i></summary>
        private bool  dirty = true;
        /// <summary>🔢 <i>Monotonic counter preserving deterministic creation order.</i></summary>
        private ulong creationCounter;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════

        public InputRegistry(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Creates and registers a new <see cref="IInputActionMap"/>.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         If a map with the specified identifier already exists, the existing instance
        ///         is returned and no new map is created.
        ///     </para>
        ///     <para>
        ///         Creating a new map invalidates the internal priority cache.
        ///     </para>
        /// </remarks>
        /// <param name="name">📄 <i>Unique string identifier for the action map.</i></param>
        /// <param name="priority">📊 <i>Evaluation priority. Higher values are evaluated earlier.</i></param>
        /// <returns>
        ///     The newly created or already registered <see cref="IInputActionMap"/> instance.
        /// </returns>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="name"/> is null, empty, or whitespace.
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
        /// <summary>
        ///     🔍 Retrieves a registered action map by its unique identifier.
        /// </summary>
        /// <param name="name">📄 <i>Target action map identifier.</i></param>
        /// <returns>
        ///     The matching <see cref="IInputActionMap"/> instance,
        ///     or <c>null</c> when no map with the specified identifier is registered.
        /// </returns>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="name"/> is null, empty, or whitespace.
        /// </exception>
        public IInputActionMap GetMap(string name)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            return maps.TryGetValue(name, out var map)
                ? map
                : null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTION
        // ════════════════════════════════════════════════════════════════════════════════
        public IInputAction RegisterAction(
            string mapName,
            string actionName,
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
        /// <summary>
        ///     🎯 Performs a global action lookup within a specified action map.
        /// </summary>
        /// <remarks>
        ///     ⚠️ <i>Performance Note:</i>
        ///     This is a convenience lookup operation and should not be used repeatedly
        ///     inside hot-loop gameplay code when a direct action reference can be retained.
        /// </remarks>
        /// <param name="mapName">📄 <i>Identifier of the target action map.</i></param>
        /// <param name="actionName">📄 <i>Identifier of the target input action.</i></param>
        /// <returns>
        ///     The resolved <see cref="InputAction"/> instance,
        ///     or <c>null</c> if the map or action does not exist.
        /// </returns>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="mapName"/> or <paramref name="actionName"/>
        ///     is null, empty, or whitespace.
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
        // CONTEXT WHITELIST
        // ════════════════════════════════════════════════════════════════════════════════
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
