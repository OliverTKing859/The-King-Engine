using TKingEngine.Abstractions.Core.Engine.Logger;

using TKingEngine.Modules.Input.Actions;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Abstractions.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Input.Action.Type;
using TKingEngine.Abstractions.Input.Context.Handle;
using TKingEngine.Abstractions.Input;
using TKingEngine.Abstractions.Input.Action;

namespace TKingEngine.Modules.Input.Registry
{
    /// <summary>
    /// Central registry responsible for managing all <see cref="InputActionMap"/> instances.
    /// </summary>
    /// <remarks>
    /// This class represents the core of the input pipeline within the engine.
    /// It orchestrates:
    /// <list type="bullet">
    /// <item>Creation and storage of input maps</item>
    /// <item>Priority-based evaluation</item>
    /// <item>Global action lookup</item>
    /// </list>
    ///
    /// The registry is evaluated once per frame by the engine loop.
    /// </remarks>
    public sealed class InputRegistry : IInputRegistry
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Engine logger
        private readonly ILogger logger;
        // ═══ Dictionary mapping action map names to their corresponding
        private readonly Dictionary<string, InputActionMap> maps = new();
        // ═══ Cache sorted Maps
        private List<InputActionMap> sortedMaps = new();
        // ═══ Marks the sorted map cache as outdated.
        private bool dirty = true;
        // ═══ Indicates whether the engine default input map ("Engine") has already been registered.
        private bool engineDefaultsRegistered;
        // ═══ Global creation counter used to preserve deterministic ordering of input maps.
        private ulong creationCounter;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputRegistry"/> class.
        /// </summary>
        /// <param name="logger">Engine logger instance.</param>
        public InputRegistry(ILogger logger)
        {
            this.logger = logger;

            logger.Info("[INPUT] InputRegistry initialized");
        }

        // ════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new <see cref="InputActionMap"/> or returns an existing one.
        /// </summary>
        /// <param name="name">Unique map name.</param>
        /// <param name="priority">Evaluation priority.</param>
        /// <returns>The newly created <see cref="InputActionMap"/> or the existing one if it already exists.</returns>
        public IInputActionMap CreateMap(string name, int priority = 0)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                logger.Error("[INPUT] Map name cannot be null, empty or whitespace");
                throw new ArgumentException("Map name cannot be null or whitespace.", nameof(name));
            }

            if (maps.ContainsKey(name))
            {
                logger.Warn($"[INPUT] Map '{name}' already exists");
                return maps[name];
            }

            var map = new InputActionMap(
                name,
                logger,
                priority,
                creationCounter++
                );

            maps[name] = map;

            dirty = true;

            logger.Info($"[INPUT] Map '{name}' created with priority {priority}");

            return map;
        }

        /// <summary>
        /// Retrieves a map by name.
        /// </summary>
        /// <param name="name">Map name.</param>
        /// <returns>The map or null if not found.</returns>
        public IInputActionMap? GetMap(string name)
            => maps.TryGetValue(name, out var map) ? map : null;

        public void RegisterContext(InputContextHandle handle, params string[] mapnames)
        { }

        // ════════════════════════════════════════════════════════════
        // GET ACTION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Searches for an action across all maps.
        /// </summary>
        /// <param name="name">Action name.</param>
        /// <returns>The first matching <see cref="InputAction"/> or null.</returns>
        /// <remarks>
        /// This is a convenience method and not optimized for frequent use.
        /// Prefer direct map access in performance-critical systems.
        /// </remarks>
        public InputAction? GetAction(string mapName, string actionName)
        {
            if (!maps.TryGetValue(mapName, out var map))
                return null;

            return map.GetAction(actionName);
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE LOOP (ENGINE CRITICAL PATH)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Processes all enabled input maps.
        /// </summary>
        /// <param name="analyzer">Input analyzer providing device state.</param>
        /// <remarks>
        /// Called once per frame by the engine.
        /// 
        /// Maps are evaluated in descending priority order.
        /// 
        /// ⚠ Performance critical:
        /// Avoid allocations and unnecessary LINQ in future extensions.
        /// </remarks>
        internal void Process(InputAnalyzer analyzer)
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

        /// <summary>
        /// Clears all registered <see cref="InputActionMap"/> instances from the registry.
        /// </summary>
        public void Clear()
        {
            foreach (var map in maps.Values)
                map.Destroy();

            maps.Clear();
            sortedMaps.Clear();

            engineDefaultsRegistered = false;
            dirty = false;

            logger.Info("[INPUT] All input maps cleared");
        }

        // ════════════════════════════════════════════════════════════
        // ENGINE DEFAULTS (CLEANED)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers the default engine input configuration.
        /// FOR DEBUGGEN, NOT GAMEPLAY OR GAME ONLY
        /// </summary>
        /// <remarks>
        /// This method defines baseline controls such as movement and system actions.
        /// Should be called during engine initialization.
        /// </remarks>
        public void RegisterEngineDefault()
        {
            if (engineDefaultsRegistered)
            {
                logger.Warn("[INPUT] Engine default already registered - skipping");
                return;
            }

            var map = CreateMap("Engine", priority: 100);

            map.Register("ToggleCursorLock", InputActionType.Held)
                .AddKey(KeyCode.Escape);

            map.Register("MoveForward", InputActionType.Held)
                .AddKey(KeyCode.W)
                .AddAxis(GamepadAxis.LeftStickY);

            map.Register("MoveBackward", InputActionType.Held)
                .AddKey(KeyCode.S)
                .AddAxis(GamepadAxis.LeftStickY);

            map.Register("MoveLeft", InputActionType.Held)
                .AddKey(KeyCode.A)
                .AddAxis(GamepadAxis.LeftStickX);

            map.Register("MoveRight", InputActionType.Held)
                .AddKey(KeyCode.D)
                .AddAxis(GamepadAxis.LeftStickX);

            map.Register("Sprint", InputActionType.Held)
                .AddKey(KeyCode.LeftShift)
                .AddGamepad(GamepadButton.Y);

            map.Register("MoveUp", InputActionType.Held)
                .AddKey(KeyCode.Space)
                .AddGamepad(GamepadButton.RightBumper);

            map.Register("MoveDown", InputActionType.Held)
                .AddKey(KeyCode.LeftControl)
                .AddGamepad(GamepadButton.LeftBumper);

            map.Register("MoveUpDouble", InputActionType.DoublePress)
                .AddKey(KeyCode.V);

            map.Register("MoveUpLong", InputActionType.LongPress)
                .AddKey(KeyCode.C);

            map.Register("Debug", InputActionType.Held)
                .AddKey(KeyCode.F3, KeyCode.G);

            engineDefaultsRegistered = true;
            logger.Info("[INPUT] Engine default map registered");
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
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