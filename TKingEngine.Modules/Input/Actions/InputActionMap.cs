using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Registry;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Action;
using TKingEngine.Abstractions.Module.Input.Action.Type;

namespace TKingEngine.Modules.Input.Actions
{
    /// <summary>
    ///     ⚙️ Manages a grouped collection of <see cref="InputAction"/> instances with priority-based execution order.
    /// </summary>
    /// <remarks>
    ///     The <see cref="InputActionMap"/> is a structural container inside the input pipeline.
    ///     It groups related actions (e.g. movement, combat, UI) and controls their evaluation order
    ///     through a deterministic priority system.
    ///
    ///     This class is evaluated by <see cref="InputRegistry"/> and does not contain any raw input logic itself.
    ///     It is purely responsible for organization, lookup and lifecycle control.
    /// </remarks>
    public sealed class InputActionMap : IInputActionMap
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly ILogger            logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "ActionMap";


        // ═══ 📦 Internal storage for all registered input actions
        private readonly List<InputAction>               actions      = new(16);
        // ═══ 🧭 Fast lookup table for O(1) access by action name
        private readonly Dictionary<string, InputAction> actionLookup = new(16);

        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ 📦 Deterministic creation order
        internal ulong CreationIndex { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Unique name identifier of this action map.</summary>
        public string Name { get; }

        /// <summary>⚙️ Determines execution order (lower = earlier).</summary>
        public int Priority { get; }

        /// <summary>🔼 Indicates whether this action map is currently active.</summary>
        public bool Enabled { get; private set; } = true;

        /// <summary>🚩 Indicates whether this action map has been destroyed.</summary>
        public bool IsDestroyed { get; private set; }


        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Creates a new instance of <see cref="InputActionMap"/>.
        /// </summary>
        /// <param name="mapName">Unique map identifier.</param>
        /// <param name="logger">Engine logger instance for diagnostics.</param>
        /// <param name="priority">Evaluation priority (lower = earlier execution).</param>
        public InputActionMap(
            string  mapName,
            int     priority,
            ulong   creationIndex,
            ILogger logger
            )
        {
            Name          = mapName;
            Priority      = priority;
            CreationIndex = creationIndex;

            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                $"ActionMap '{Name}' created with priority {Priority}"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC API - ACTION MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Adds a new <see cref="InputAction"/> to this map.
        /// </summary>
        /// <param name="action">Action instance to register.</param>
        /// <returns>The current map instance for fluent chaining.</returns>
        /// <remarks>
        ///     Duplicate names are ignored to ensure deterministic lookup behavior.
        /// </remarks>
        public InputActionMap Add(InputAction action)
        {
            if (actionLookup.ContainsKey(action.Name))
            {
                logger.Warn(
                LogCategory,
                LogContext,
                $"Duplicate Action '{action.Name}' in Map '{Name}' ignored"
                );

                return this;
            }

            actions.Add(action);
            actionLookup[action.Name] = action;

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Adds multiple <see cref="InputAction"/> instances.
        /// </summary>
        /// <param name="inputActions">Collection of actions to register.</param>
        /// <returns>The current map instance.</returns>
        public InputActionMap AddRange(IEnumerable<InputAction> inputActions)
        {
            foreach (var action in inputActions)
            {
                Add(action);
            }

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧭 Retrieves an action by its unique name.
        /// </summary>
        /// <param name="actionName">Action identifier.</param>
        /// <returns>The found <see cref="InputAction"/> or null if not found.</returns>
        public InputAction? GetAction(string actionName)
            => actionLookup.TryGetValue(actionName, out var action)
                ? action
                : null;

        /// <summary>
        ///     📜 Registers a new action or returns an existing one if already present.
        /// </summary>
        /// <param name="mapName">Unique action name.</param>
        /// <param name="actionType">Behavior type of the action.</param>
        /// <returns>The existing or newly created <see cref="InputAction"/>.</returns>
        /// <remarks>
        ///     This method guarantees uniqueness per map.
        /// </remarks>
        public IInputAction Register(
            string          mapName,
            InputActionType actionType
            )
        {
            if (actionLookup.TryGetValue(mapName,out var existing))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Action '{mapName}' already exists in map '{Name}'"
                );

                return existing;
            }

            var action = new InputAction(
                mapName,
                actionType
            );

            actions.Add(action);
            actionLookup[mapName] = action;

            return action;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE CONTROL
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Enable()
        {
            if (Enabled)
                return;

            Enabled = true;
            logger.Debug(
                LogCategory,
                LogContext,
                $"ActionMap '{Name}' enabled"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Disable()
        {
            if (!Enabled)
                return;

            Enabled = false;
            logger.Debug(
                LogCategory,
                LogContext,
                $"ActionMap '{Name}' disabled"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SetEnabled(bool value)
        {
            if (Enabled == value)
                return;

            Enabled = value;

            logger.Debug(
                LogCategory,
                LogContext,
                $"ActionMap '{Name}' state changed to {(Enabled ? "ENABLED" : "DISABLED")}"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Clears all registered actions and resets their internal state.
        /// </summary>
        /// <remarks>
        ///     This is typically used during engine shutdown or scene reload.
        /// </remarks>
        public void Clear()
        {
            for (int i = 0; i < actions.Count; i++)
                actions[i].Reset();

            actions.Clear();
            actionLookup.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚠️ Permanently destroys this action map and clears all data.
        /// </summary>
        public void Destroy()
        {
            if (IsDestroyed)
                return;

            Clear();

            IsDestroyed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                $"ActionMap '{Name}' destroyed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EVALUATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Evaluates all actions in this map using the provided input analyzer.
        /// </summary>
        /// <param name="analyzer">Input analysis context.</param>
        /// <remarks>
        ///     Called exclusively by <see cref="InputRegistry"/>.
        ///     This method must remain allocation-free and deterministic.
        /// </remarks>
        internal bool Evaluate(InputAnalyzer analyzer)
        {
            if (IsDestroyed)
                return false;

            for (int i = 0, count = actions.Count; i < count; i++)
            {
                var action = actions[i];

                action.Evaluate(analyzer);

                if (action.Consumed)
                    return true;
            }

            return false;
        }
    }
}
