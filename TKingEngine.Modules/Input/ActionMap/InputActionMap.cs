using TKingEngine.Modules.Input.Analyzer;

using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Modules.Input.Action;
using TKingEngine.API.Input.Action.Type;

using TKingEngine.Modules.Input.ActionMap;

namespace TKingEngine.Modules.Input.Map
{
    /// <summary>
    ///     🧱 Priority-ordered container that groups related <see cref="InputAction" /> instances.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Organizes input actions into logical categories such as UI, Gameplay,
    ///         Combat, or Vehicle control.
    ///     </para>
    ///     <para>
    ///         The map itself does not own activation state. Whether this map participates
    ///         in input evaluation is determined by the active input context through the
    ///         input registry.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputActionMap" />
    ///         <seealso cref="InputAction" />
    ///     </para>
    /// </remarks>
    internal sealed class InputActionMap : IInputActionMap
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
        private readonly List<IInputAction>               actions      = new(16);
        /// <summary>🔍 <i>Lookup dictionary for fast action access by name.</i></summary>
        private readonly Dictionary<string, IInputAction> actionLookup = new(16);

        // ════════════════════════════════════════════════════════════════════════════════

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Unique identifier name of this action map.</summary>
        public string Name          { get; }
        /// <summary>⏱️ <i>Index defining deterministic creation order.</i></summary>
        public ulong  CreationIndex { get; }
        /// <summary>📊 Priority ranking dictating execution order during input evaluation.</summary>
        public int    Priority      { get; }

        /// <summary>🔼 Indicates whether this action map is active for frame evaluation.</summary>
        //public bool Enabled     { get; private set; } = true;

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
        // REGISTER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a new action or returns an existing one if already present.
        /// </summary>
        /// <param name="actionName">Unique action name.</param>
        /// <param name="actionType">Behavior type of the action.</param>
        /// <returns>The existing or newly created <see cref="InputAction"/>.</returns>
        /// <remarks>
        ///     This method guarantees uniqueness per map.
        /// </remarks>
        public IInputAction Register(
            string          actionName,
            InputActionType actionType
            )
        {
            if (IsDestroyed)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Cannot register Action '{actionName}' in destroyed Map '{Name}'."
                );

                throw new InvalidOperationException(
                    $"Cannot register Action '{actionName}' in destroyed Map '{Name}'."
                );
            }

            if (actionLookup.TryGetValue(actionName, out var existing))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Action '{actionName}' already exists in map '{Name}'"
                );

                return existing;
            }

            var action = new InputAction(
                actionName,
                actionType
            );

            AddInternal(action);

            return action;
        }
        
        // ════════════════════════════════════════════════════════════════════════════════
        // ADD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Adds an existing <see cref="InputAction"/> instance to this map.
        /// </summary>
        /// <param name="action">🧱 <i>Action instance to register.</i></param>
        /// <returns>🧱 <i>Self instance for method chaining.</i></returns>
        public IInputActionMap Add(IInputAction action)
        {
            if (IsDestroyed)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Cannot add Action '{action.Name}' to destroyed Map '{Name}'"
                );

                return this;
            }

            if (actionLookup.ContainsKey(action.Name))
            {
                logger.Warn(
                LogCategory,
                LogContext,
                $"Duplicate Action '{action.Name}' in Map '{Name}' ignored"
                );

                return this;
            }

            AddInternal(action);

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Retrieves a registered action by its unique name identifier.
        /// </summary>
        /// <param name="actionName">📄 <i>Name of the action to locate.</i></param>
        /// <returns>🧱 <i>The matching action instance, or null if not found.</i></returns>
        public IInputAction GetAction(string actionName)
            => actionLookup.TryGetValue(actionName, out var action)
                ? action
            : null;

        // ════════════════════════════════════════════════════════════════════════════════
        // EVALUATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Evaluates all registered actions within this map against current hardware states.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input analysis context instance.</i></param>
        /// <returns>🚩 <i>True if an action in this map was consumed; false otherwise.</i></returns>
        public bool Evaluate(IInputAnalyzer analyzer)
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
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧩 Adds an action to the internal ordered list and lookup dictionary.
        /// </summary>
        /// <param name="action">🧱 <i>Action instance to store.</i></param>
        private void AddInternal(IInputAction action)
        {
            actions.Add(action);
            actionLookup[action.Name] = action;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Removes all registered actions after clearing their event subscriptions.
        /// </summary>
        private void Clear()
        {
            for (int i = 0; i < actions.Count; i++)
                actions[i].Reset();

            actions.Clear();
            actionLookup.Clear();
        }

    }
}
