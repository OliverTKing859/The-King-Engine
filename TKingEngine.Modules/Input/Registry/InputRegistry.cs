using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Modules.Input.Action;
using TKingEngine.Modules.Input.ActionMap;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Map;

namespace TKingEngine.Modules.Input.Registry
{
    /// <summary>
    ///     📜 Central management registry for action maps, priority sorting, and frame processing.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Manages action-map registration, deterministic priority ordering,
    ///         and frame evaluation.
    ///     </para>
    ///     <para>
    ///         The registry does not use per-map activation state. Instead, the
    ///         currently selected input context supplies a whitelist of maps that
    ///         are permitted to participate in evaluation.
    ///     </para>
    ///     <para>
    ///         A map outside the current whitelist is ignored automatically during
    ///         processing.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Thread-Safety Note:</b>
    ///         This registry is designed for single-threaded engine execution.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputRegistry"/>
    ///         <seealso cref="InputActionMap"/>
    ///         <seealso cref="InputAnalyzer"/>
    ///     </para>
    /// </remarks>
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
        private readonly Dictionary<string, IInputActionMap> maps         = new();
        /// <summary>📦 <i>Cached collection of action maps sorted by evaluation priority.</i></summary>
        private readonly List<IInputActionMap>               sortedMaps   = new();
        /// <summary>📋 <i>Whitelist containing the action maps permitted to participate in the current input evaluation state.</i></summary>
        private readonly HashSet<string>                mapWhitelist = new(StringComparer.Ordinal);

        /// <summary>🚩 <i>Indicates whether the sorted map cache requires rebuilding.</i></summary>
        private bool  dirty = true;
        /// <summary>🔢 <i>Monotonic counter preserving deterministic creation order.</i></summary>
        private ulong creationCounter;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputRegistry"/> class.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service instance used for registry diagnostics.</i></param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="logger"/> is null.</exception>
        public InputRegistry(ILogger logger)
        {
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
                    $"Map '{name}' already exists"
                );

                return existingMap;
            }

            var map = new InputActionMap(
                name,
                priority,
                creationCounter++,
                logger
            );

            maps[name] = map;

            dirty = true;

            logger.Debug(
                LogCategory,
                LogContext,
                $"Map '{name}' created with priority {priority}"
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
            ArgumentException.ThrowIfNullOrWhiteSpace(mapName);
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            if (!maps.TryGetValue(mapName, out var map))
                return null;

            return map.GetAction(actionName);
        }
        // ════════════════════════════════════════════════════════════════════════════════
        // CONTEXT WHITELIST
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📋 Replaces the current action-map whitelist.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The supplied collection represents the complete set of action maps
        ///         permitted to participate in input evaluation.
        ///     </para>
        ///     <para>
        ///         Maps not contained in the whitelist are automatically ignored during
        ///         <see cref="Process" />.
        ///     </para>
        /// </remarks>
        /// <param name="mapNames">
        ///     📋 <i>Complete whitelist of permitted action-map identifiers.</i>
        /// </param>
        public void SetMapWhitelist(IReadOnlyList<String> mapNames)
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
        // UPDATE LOOP
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Evaluates all whitelisted input maps in descending priority order.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         ⚡ <b>Engine Critical Path:</b>
        ///         This method is intended to be called continuously from the engine's
        ///         main update loop.
        ///     </para>
        ///     <para>
        ///         Maps outside the current input-context whitelist are ignored.
        ///     </para>
        ///     <para>
        ///         Processing stops immediately when a whitelisted map consumes
        ///         the current input state.
        ///     </para>
        ///     <para>
        ///         ⛔ <b>Main Thread Only:</b>
        ///         Must be executed exclusively on the engine main thread.
        ///     </para>
        /// </remarks>
        /// <param name="analyzer">🛠️ <i>Input analyzer providing the current hardware input state.</i></param>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="analyzer"/> is null.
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

                bool consumed = map.Evaluate(analyzer);

                if (consumed)
                    break;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CLEAR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys all registered input action maps and clears registry storage.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         All registered maps are destroyed before the registry collections are cleared.
        ///     </para>
        ///     <para>
        ///         The creation counter intentionally remains monotonic and is not reset.
        ///         This preserves deterministic creation identity across registry clears.
        ///     </para>
        /// </remarks>
        public void Clear()
        {
            var valueList = maps.Values.ToList();

            for (int i = 0; i < valueList.Count; i++)
                valueList[i].Destroy();

            maps.Clear();
            sortedMaps.Clear();
            mapWhitelist.Clear();

            dirty = false;

            logger.Debug(
                LogCategory,
                LogContext,
                "All input maps cleared"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Rebuilds the cached action-map collection and sorts it
        ///     by priority and deterministic creation order.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Maps are sorted in descending priority order.
        ///     </para>
        ///     <para>
        ///         When two maps have the same priority, the map created earlier
        ///         is evaluated first.
        ///     </para>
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

                    return a.CreationIndex.CompareTo(b.CreationIndex);
                }
            );

            dirty = false;
        }
    }
}
