using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Registry;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Action;
using TKingEngine.Abstractions.Module.Input.Action.Type;

namespace TKingEngine.Modules.Input.Actions
{
    /// <summary>
    ///     🧱 Priority-ordered container that groups related <see cref="InputAction"/> instances into domain contexts.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Organizes input actions into logical categories (such as UI, Combat, or Vehicle control).
    ///         Maintains a deterministic execution priority and lifecycle control during frame processing.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputActionMap"/>
    ///         <seealso cref="InputAction"/>
    ///     </para>
    /// </remarks>
    public sealed class InputActionMap : IInputActionMap
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📑 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "ActionMap";


        /// <summary>📚 <i>Internal list storing registered input actions.</i></summary>
        private readonly List<InputAction>               actions      = new(16);
        /// <summary>🔍 <i>Lookup dictionary for fast action access by name.</i></summary>
        private readonly Dictionary<string, InputAction> actionLookup = new(16);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ <i>Index defining deterministic creation order.</i></summary>
        internal ulong CreationIndex { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Unique identifier name of this action map.</summary>
        public string Name     { get; }
        /// <summary>📊 Priority ranking dictating execution order during input evaluation.</summary>
        public int    Priority { get; }
        
        /// <summary>🔼 Indicates whether this action map is active for frame evaluation.</summary>
        public bool Enabled     { get; private set; } = true;
        /// <summary>🚩 Indicates whether this action map has been destroyed.</summary>
        public bool IsDestroyed { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputActionMap"/> class.
        /// </summary>
        /// <param name="mapName">📄 <i>Unique action map identifier.</i></param>
        /// <param name="priority">📊 <i>Evaluation priority sorting rank.</i></param>
        /// <param name="creationIndex">⏱️ <i>Deterministic creation sequence index.</i></param>
        /// <param name="logger">🖨️ <i>Logging service instance for diagnostics.</i></param>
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
        ///     📜 Adds an existing <see cref="InputAction"/> instance to this map.
        /// </summary>
        /// <param name="action">🧱 <i>Action instance to register.</i></param>
        /// <returns>🧱 <i>Self instance for method chaining.</i></returns>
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
        ///     📜 Registers multiple <see cref="InputAction"/> instances into this map.
        /// </summary>
        /// <param name="inputActions">📚 <i>Collection of input actions to register.</i></param>
        /// <returns>🧱 <i>Self instance for method chaining.</i></returns>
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
        ///     🔍 Retrieves a registered action by its unique name identifier.
        /// </summary>
        /// <param name="actionName">📄 <i>Name of the action to locate.</i></param>
        /// <returns>🧱 <i>The matching action instance, or null if not found.</i></returns>
        public InputAction? GetAction(string actionName)
            => actionLookup.TryGetValue(actionName, out var action)
                ? action : null;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a new action or returns an existing one if already present.
        /// </summary>
        /// <param name="actionMapName">Unique action name.</param>
        /// <param name="actionType">Behavior type of the action.</param>
        /// <returns>The existing or newly created <see cref="InputAction"/>.</returns>
        /// <remarks>
        ///     This method guarantees uniqueness per map.
        /// </remarks>
        public IInputAction Register(
            string          actionMapName,
            InputActionType actionType
            )
        {
            if (actionLookup.TryGetValue(actionMapName,out var existing))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Action '{actionMapName}' already exists in map '{Name}'"
                );

                return existing;
            }

            var action = new InputAction(
                actionMapName,
                actionType
            );

            actions.Add(action);
            actionLookup[actionMapName] = action;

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
        ///     🧹 Removes all registered actions after clearing their event subscriptions.
        /// </summary>
        public void Clear()
        {
            for (int i = 0; i < actions.Count; i++)
                actions[i].Reset();

            actions.Clear();
            actionLookup.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Permanently destroys this action map and clears all underlying storage.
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
        ///     ⚙️ Evaluates all registered actions within this map against current hardware states.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input analysis context instance.</i></param>
        /// <returns>🚩 <i>True if an action in this map was consumed; false otherwise.</i></returns>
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
