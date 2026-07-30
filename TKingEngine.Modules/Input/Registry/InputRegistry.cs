using TKingEngine.Modules.Input.Actions;
using TKingEngine.Modules.Input.Analyzer;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Action;
using TKingEngine.Abstractions.Module.Input.Context.Handle;

namespace TKingEngine.Modules.Input.Registry
{
    /// <summary>
    ///     📜 Central management registry for action maps, priority sorting, and frame processing.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Serves as the core input storage and orchestration component within the module layer.
    ///         It manages map lifecycles, guarantees deterministic sorting by priority and creation order, 
    ///         and routes frame evaluation requests through active maps.
    ///     </para>
    ///     <para>
    ///         The primary operational workflow follows these responsibilities:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="CreateMap"/></term>
    ///                 <description>🗺️ <i>Instantiates and registers new action maps into internal storage.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Process"/></term>
    ///                 <description>🔄 <i>Evaluates active maps in descending priority order during engine update loops.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Clear"/></term>
    ///                 <description>🧹 <i>Disposes managed action maps and resets registry state.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Thread-Safety Note:</b> This registry is designed for single-threaded engine execution. Concurrent access is unsupported.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputRegistry"/>
    ///         <seealso cref="InputActionMap"/>
    ///         <seealso cref="InputAnalyzer"/>
    ///     </para>
    /// </remarks>
    public sealed class InputRegistry : IInputRegistry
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

        /// <summary>📚 <i>Dictionary storage mapping action map names to their concrete instances.</i></summary>
        private readonly Dictionary<string, InputActionMap> maps       = new();
        /// <summary>📦 <i>Cached list of action maps sorted by evaluation priority.</i></summary>
        private List<InputActionMap>                        sortedMaps = new();
        
        /// <summary>🚩 <i>Status flag indicating whether the sorted map cache requires rebuilding.</i></summary>
        private bool  dirty = true;
        /// <summary>🔢 <i>Monotonic counter preserving deterministic creation order during priority ties.</i></summary>
        private ulong creationCounter;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputRegistry"/> class with a logging service.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service instance used for registry diagnostics.</i></param>
        public InputRegistry(ILogger logger)
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Creates a new <see cref="InputActionMap"/> or returns an existing instance if previously registered.
        /// </summary>
        /// <remarks>
        ///     Instantiating a new map marks the internal priority cache dirty to force a resort during the next frame tick.
        /// </remarks>
        /// <param name="name">📄 <i>Unique string identifier for the action map.</i></param>
        /// <param name="priority">📊 <i>Evaluation priority order. Higher numbers evaluate earlier.</i></param>
        /// <returns>The newly created or existing <see cref="IInputActionMap"/> instance.</returns>
        /// <exception cref="ArgumentException">💥 Thrown when <paramref name="name"/> is null, empty, or whitespace.</exception>
        public IInputActionMap CreateMap(
            string name,
            int    priority = 0
            )
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "Map name cannot be null, empty or whitespace"
                );

                throw new ArgumentException(
                    $"{LogCategory}:{LogContext} Map name cannot be null or whitespace.",
                    nameof(name)
                );
            }

            if (maps.ContainsKey(name))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Map '{name}' already exists"
                );

                return maps[name];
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
        ///     🔍 Retrieves a registered action map instance by its string identifier.
        /// </summary>
        /// <param name="name">📄 <i>Target map name.</i></param>
        /// <returns>The matching <see cref="IInputActionMap"/> instance, or <c>null</c> if not found.</returns>
        public IInputActionMap? GetMap(string name)
            => maps.TryGetValue(name, out var map) ? map : null;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers input action maps for a future input context association.
        /// </summary>
        /// <remarks>
        ///     ⚠️ Currently acts as a placeholder and does not store any context bindings.
        /// </remarks>
        /// <param name="handle">📋 Target input context identifier.</param>
        /// <param name="mapnames">📄 Action map names intended for this context.</param>
        public void RegisterContext(InputContextHandle handle, params string[] mapnames) { }

        // ════════════════════════════════════════════════════════════════════════════════
        // GET ACTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Performs a global action lookup within a specified map.
        /// </summary>
        /// <remarks>
        ///     ⚠️ <i>Performance Warning:</i> Convenience query method. Avoid calling directly in hot loop code paths.
        /// </remarks>
        /// <param name="mapName">📄 <i>Identifier of the target action map.</i></param>
        /// <param name="actionName">📄 <i>Identifier of the target input action.</i></param>
        /// <returns>The resolved <see cref="InputAction"/> instance, or <c>null</c> if either map or action does not exist.</returns>
        public InputAction? GetAction(
            string mapName,
            string actionName
            )
        {
            if (!maps.TryGetValue(mapName, out var map))
                return null;

            return map.GetAction(actionName);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE LOOP (ENGINE CRITICAL PATH)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Evaluates all active input maps in descending priority order using the provided analyzer.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         ⚡ <b>Engine Critical Path:</b> Called continuously during the main engine loop execution.
        ///     </para>
        ///     <para>
        ///         ⛔ <b>Main Thread Only:</b> Must be executed exclusively on the engine main thread.
        ///     </para>
        /// </remarks>
        /// <param name="analyzer">🛠️ <i>Input analyzer processing hardware input states.</i></param>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when the analyzer instance is null.
        /// </exception>
        public void Process(InputAnalyzer analyzer)
        {
            if (dirty)
                RebuildSortedMaps();

            for (int i = 0; i < sortedMaps.Count; i++)
            {
                var map = sortedMaps[i];

                if (!map.Enabled)
                    continue;

                bool consumed = map.Evaluate(analyzer);

                if (consumed)
                    break;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys all registered input action maps and resets internal registry state.
        /// </summary>
        /// <remarks>
        ///     Removes all stored maps, clears cached sorting data, and restores the registry to its initial state.
        /// </remarks>
        public void Clear()
        {
            foreach (var map in maps.Values)
                map.Destroy();

            maps.Clear();
            sortedMaps.Clear();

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
        ///     👋 Rebuilds and sorts the internal cached list of action maps based on priority and creation index.
        /// </summary>
        private void RebuildSortedMaps()
        {
            sortedMaps.Clear();
            sortedMaps.AddRange(maps.Values);
            sortedMaps.Sort((a, b) =>
            {
                int priorityCompare = b.Priority.CompareTo(a.Priority);

                if (priorityCompare != 0)
                    return priorityCompare;

                return a.CreationIndex.CompareTo(b.CreationIndex);
            });

            dirty = false;
        }
    }
}