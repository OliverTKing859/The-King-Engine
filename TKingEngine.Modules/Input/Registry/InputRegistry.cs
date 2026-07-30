using TKingEngine.Modules.Input.Actions;
using TKingEngine.Modules.Input.Analyzer;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Action;
using TKingEngine.Abstractions.Module.Input.Context.Handle;

namespace TKingEngine.Modules.Input.Registry
{
    /// <summary>
    ///     🧭 Central registry responsible for managing all <see cref="InputActionMap"/> instances.
    /// </summary>
    /// <remarks>
    ///     ⚙️ This class represents the core of the input pipeline within the engine.
    ///     It orchestrates:
    ///     <list type="bullet">
    ///         <item>Creation and storage of input maps</item>
    ///         <item>Priority-based evaluation</item>
    ///         <item>Global action lookup</item>
    ///     </list>
    ///
    ///     📜 The registry is evaluated once per frame by the engine loop.
    /// </remarks>
    public sealed class InputRegistry : IInputRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly ILogger            logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "Registry";

        // ═══ 📚 Dictionary mapping action map names to their corresponding
        private readonly Dictionary<string, InputActionMap> maps = new();
        // ═══ 📦 Cache sorted Maps
        private List<InputActionMap> sortedMaps = new();
        // ═══ 🚩 Marks the sorted map cache as outdated.
        private bool dirty = true;
        // ═══ 📦 Global creation counter used to preserve deterministic ordering of input maps.
        private ulong creationCounter;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Initializes a new instance of the <see cref="InputRegistry"/> class.
        /// </summary>
        /// <param name="logger">Engine logger instance.</param>
        public InputRegistry(ILogger logger)
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Creates a new <see cref="InputActionMap"/> or returns an existing one.
        /// </summary>
        /// <param name="name">Unique map name.</param>
        /// <param name="priority">Evaluation priority.</param>
        /// <returns>The newly created <see cref="IInputActionMap"/> or the existing one if it already exists.</returns>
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
        ///     📄 Retrieves a map by name.
        /// </summary>
        /// <param name="name">Map name.</param>
        /// <returns>The map or null if not found.</returns>
        public IInputActionMap? GetMap(string name)
            => maps.TryGetValue(name, out var map) ? map : null;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers one or more input action maps to a specific input context.
        /// </summary>
        /// <param name="handle">
        ///     Target input context handle used for grouping and activation control.
        /// </param>
        /// <param name="mapnames">
        ///     Collection of map names that should belong to the specified context.
        /// </param>
        public void RegisterContext(InputContextHandle handle, params string[] mapnames) { }

        // ════════════════════════════════════════════════════════════════════════════════
        // GET ACTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Searches for an action across all maps.
        /// </summary>
        /// <remarks>
        ///     ⚠️ This is a convenience method and not optimized for frequent use.
        ///     Prefer direct map access in performance-critical systems.
        /// </remarks>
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
        ///     🔄 Processes all enabled input maps.
        /// </summary>
        /// <remarks>
        ///     ⌛ alled once per frame by the engine.
        ///
        ///     🗺️ Maps are evaluated in descending priority order.
        ///
        ///     ⚠ Performance critical:
        ///     Avoid allocations and unnecessary LINQ in future extensions.
        /// </remarks>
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
        ///     🧹 Clears all registered <see cref="IInputActionMap"/> instances from the registry.
        /// </summary>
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