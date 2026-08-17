using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.Modules.Input.Action;
using TKingEngine.Modules.Input.ActionMap;
using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.Map
{
    /// <summary>
    ///     Internal container grouping related input actions.
    /// </summary>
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
        private readonly List<IInputAction> actions = new(16);
        /// <summary>🔍 <i>Lookup dictionary for fast action access by name.</i></summary>
        private readonly Dictionary<string, IInputAction> actionLookup = new(16);
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Unique identifier name of this action map.</summary>
        public string Name          { get; }
        /// <summary>📊 Priority ranking dictating execution order during input evaluation.</summary>
        public int    Priority      { get; }
        /// <summary>⏱️ <i>Index defining deterministic creation order.</i></summary>
        public ulong  CreationIndex { get; }
        /// <summary>🚩 Indicates whether this action map has been destroyed.</summary>
        public bool   IsDestroyed   { get; private set; }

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
            string  name,
            int     priority,
            ulong   creationIndex,
            ILogger logger
        )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(logger);

            Name          = name;
            Priority      = priority;
            CreationIndex = creationIndex;

            this.logger   = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                $"ActionMap '{Name}' created with priority {Priority}."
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
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            ThrowIfDestroyed();

            if (actionLookup.TryGetValue(actionName, out var existing))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Action '{actionName}' already exists in map '{Name}'."
                );

                return existing;
            }

            var action = new InputAction(actionName, actionType);

            actions.Add(action);
            actionLookup.Add(actionName, action);

            return action;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Retrieves a registered action by its unique name identifier.
        /// </summary>
        /// <param name="actionName">📄 <i>Name of the action to locate.</i></param>
        /// <returns>🧱 <i>The matching action instance, or null if not found.</i></returns>
        public IInputAction GetAction(string actionName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            return actionLookup.TryGetValue(
                actionName,
                out var action
            )
                ? action
                : null;
        }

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
            ArgumentNullException.ThrowIfNull(analyzer);

            if (IsDestroyed)
                return false;

            for (int i = 0; i < actions.Count; i++)
            {
                var action = actions[i];

                action.Evaluate(analyzer);

                if (action.Consumed)
                    return true;
            }

            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DESTROY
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
                $"ActionMap '{Name}' destroyed."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        /// <exception cref="InvalidOperationException"></exception>
        private void ThrowIfDestroyed()
        {
            if (!IsDestroyed)
                return;

            throw new InvalidOperationException(
                $"Cannot modify destroyed input map '{Name}'."
            );
        }
    }
}