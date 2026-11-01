using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Action.Type;

using TKingEngine.Modules.Input.Action;
using TKingEngine.Modules.Input.ActionMap;
using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.Map
{
    /// <summary>
    ///     🧱 <b>Internal input action map</b> grouping related input actions and
    ///     providing their registration, lookup, evaluation, and destruction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 The action map maintains both an ordered collection of registered
    ///         actions and a name-based lookup for retrieving individual actions.
    ///     </para>
    ///
    ///     <para>
    ///         📊 <see cref="Priority"/> and <see cref="CreationIndex"/> provide the
    ///         metadata required to identify the map's evaluation ordering.
    ///     </para>
    ///
    ///     <para>
    ///         ⚙️ Evaluation processes the registered actions in their stored order
    ///         and stops when an action reports that it has been consumed.
    ///     </para>
    ///
    ///     <para>
    ///         🧹 Once destroyed, the action map clears its registered actions and
    ///         cannot be modified again.
    ///     </para>
    ///
    ///     <para>
    ///         🤝 Implements <see cref="IInputActionMap"/> as the internal action map contract.
    ///     </para>
    /// </remarks>
    internal sealed class InputActionMap : IInputActionMap
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger used for action map diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📑 <i>Logging category used for input action map operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying the action map.</i></summary>
        private static readonly string      LogContext  = "ActionMap";

        /// <summary>📚 <i>Ordered collection of registered input actions.</i></summary>
        private readonly List<IInputAction> _actions = new(16);
        /// <summary>🔍 <i>Name-based lookup of registered input actions.</i></summary>
        private readonly Dictionary<string, IInputAction> _actionLookup = new(16);
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name          { get; }
        /// <inheritdoc />
        public int    Priority      { get; }
        /// <inheritdoc />
        public ulong  CreationIndex { get; }

        /// <summary>🚩 Indicates whether this action map has been destroyed.</summary>
        public bool   IsDestroyed   { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new <see cref="InputActionMap"/> with its identifier,
        ///     evaluation priority, creation index, and logging service.
        /// </summary>
        /// <param name="name">📄 <i>Unique identifier of the action map.</i></param>
        /// <param name="priority">📊 <i>Evaluation priority of the action map.</i></param>
        /// <param name="creationIndex">⏱️ <i>Deterministic creation sequence index.</i></param>
        /// <param name="logger">🖨️ <i>Engine logging service used for diagnostics.</i></param>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="name"/> is null, empty, or consists only of whitespace.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="logger"/> is null.
        /// </exception>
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

            this._logger   = logger;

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
        ///     📜 Registers an input action in this map or returns the existing action
        ///     when the specified name is already registered.
        /// </summary>
        /// <remarks>
        ///     The action name is unique within this action map.
        /// </remarks>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="actionName"/> is null, empty, or consists only of whitespace.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when this action map has already been destroyed.
        /// </exception>
        public IInputAction Register(
            string          actionName,
            InputActionType actionType
        )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            ThrowIfDestroyed();

            if (_actionLookup.TryGetValue(actionName, out var existing))
            {
                if (existing.Type != actionType)
                    _logger.Warn(
                        LogCategory,
                        LogContext,
                        $"Action '{actionName}' already exists in map '{Name}' with type '{existing.Type}'. " +
                        $"Requested type '{actionType}' is ignored; add bindings to the existing action instead."
                    );
                else
                    _logger.Warn(
                        LogCategory,
                        LogContext,
                        $"Action '{actionName}' already exists in map '{Name}'."
                    );

                return existing;
            }

            var action = new InputAction(actionName, actionType);

            _actions.Add(action);
            _actionLookup.Add(actionName, action);

            return action;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="actionName"/> is null, empty,
        ///     or consists only of whitespace.
        /// </exception>
        /// <exception cref="KeyNotFoundException">
        ///     Thrown when no input action with the specified name is registered
        ///     in this action map.
        /// </exception>
        public IInputAction GetAction(string actionName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            if (_actionLookup.TryGetValue(actionName, out var action))
                return action;

            throw new KeyNotFoundException(
                $"Input action '{actionName}' does not exist in map '{Name}'."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EVALUATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="analyzer"/> is null.
        /// </exception>
        public bool Evaluate(IInputAnalyzer analyzer)
        {
            ArgumentNullException.ThrowIfNull(analyzer);

            if (IsDestroyed)
                return false;

            for (int i = 0; i < _actions.Count; i++)
            {
                var action = _actions[i];

                action.Evaluate(analyzer);

                if (action.Consumed)
                    return true;
            }

            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DESTROY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Calling this method more than once has no additional effect.
        /// </remarks>
        public void Destroy()
        {
            if (IsDestroyed)
                return;

            Clear();

            IsDestroyed = true;

            _logger.Debug(
                LogCategory,
                LogContext,
                $"ActionMap '{Name}' destroyed."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Clears all registered actions and resets their associated state.
        /// </summary>
        private void Clear()
        {
            for (int i = 0; i < _actions.Count; i++)
                _actions[i].Reset();

            _actions.Clear();
            _actionLookup.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚠️ Ensures that this action map has not been destroyed before modification.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the action map has already been destroyed.
        /// </exception>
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
