using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Enums.ActionType;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// Manages a collection of <see cref="InputAction"/> instances with a defined priority and name.
    /// This class is used by the <see cref="InputRegistry"/> to organize and prioritize input actions.
    /// </summary>
    /// <remarks>
    /// InputActionMaps allow grouping of related input actions (e.g., movement, interaction) and define their evaluation order.
    /// Each map can be enabled/disabled independently for fine-grained control over input behavior.
    /// </remarks>
    public sealed class InputActionMap
    {
        // ════════════════════════════════════════════════════════════
        // LOGGER (ENGINE DI)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// The <see cref="ILogger"/> instance used for logging.
        /// </summary>
        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // CORE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Unique name of the input action map.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Whether this action map is currently enabled and will be processed by the <see cref="InputRegistry"/>.
        /// </summary>
        public bool Enabled { get; private set; } = true;

        /// <summary>
        /// Priority of the action map (lower values are processed first).
        /// </summary>
        public int Priority { get; }

        /// <summary>
        /// Internal list of <see cref="InputAction"/> instances managed by this map.
        /// </summary>
        private readonly List<InputAction> actions = new();
        

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputActionMap"/> class.
        /// </summary>
        /// <param name="name">The unique name of the action map.</param>
        /// <param name="logger">The <see cref="ILogger"/> instance used for logging.</param>
        /// <param name="priority">The priority of the action map (lower values are processed first).</param>
        public InputActionMap(string name, ILogger logger, int priority = 0)
        {
            Name = name;
            Priority = priority;

            this.logger = logger;

            // Log creation of the action map
            logger.Info($"[INPUT] ActionMap '{Name}' created with priority {Priority}");
        }

        // ════════════════════════════════════════════════════════════
        // ACTION MANAGEMENT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Adds an <see cref="InputAction"/> to this map.
        /// </summary>
        /// <param name="action">The action to add.</param>
        /// <returns>The current instance for fluent API usage.</returns>
        public InputActionMap Add(InputAction action)
        {
            actions.Add(action);
            return this;
        }

        /// <summary>
        /// Adds a collection of <see cref="InputAction"/> instances to this map.
        /// </summary>
        /// <param name="inputActions">The collection of actions to add.</param>
        /// <returns>The current instance for fluent API usage.</returns>
        public InputActionMap AddRange(IEnumerable<InputAction> inputActions)
        {
            actions.AddRange(inputActions);
            return this;
        }

        /// <summary>
        /// Retrieves an <see cref="InputAction"/> by its name.
        /// </summary>
        /// <param name="name">The name of the action to find.</param>
        /// <returns>The found action, or <c>null</c> if not found.</returns>
        public InputAction? GetAction(string name)
            => actions.FirstOrDefault(a => a.Name == name);

        // ════════════════════════════════════════════════════════════
        // STATE CONTROL
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Enables this action map, allowing it to be processed by the <see cref="InputRegistry"/>.
        /// </summary>
        public void Enable()
        {
            if (Enabled)
                return;

            Enabled = true;
            logger.Info($"[INPUT] ActionMap '{Name}' enabled");
        }

        /// <summary>
        /// Disables this action map, preventing it from being processed by the <see cref="InputRegistry"/>.
        /// </summary>
        public void Disable()
        {
            if (!Enabled)
                return;

            Enabled = false;
            logger.Info($"[INPUT] ActionMap '{Name}' disabled");
        }

        /// <summary>
        /// Sets the enabled state of this action map.
        /// </summary>
        /// <param name="value">The new enabled state.</param>
        public void SetEnabled(bool value)
        {
            if (Enabled == value)
                return;

            Enabled = value;

            logger.Info($"[INPUT] ActionMap '{Name}' state changed to {(Enabled ? "ENABLED" : "DISABLED")}");
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE (ENGINE PIPELINE)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Evaluates all registered <see cref="InputAction"/> instances in this map.
        /// This method is called by the <see cref="InputRegistry"/> and should not be invoked manually.
        /// </summary>
        /// <param name="analyzer">The <see cref="InputAnalyzer"/> to use for evaluating input states.</param>
        internal void Evaluate(InputAnalyzer analyzer)
        {
            if (!Enabled)
                return;

            foreach (var action in actions)
            {
                action.Evaluate(analyzer);
            }
        }

        // ════════════════════════════════════════════════════════════
        // REGISTER API
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers a new <see cref="InputAction"/> in this map.
        /// </summary>
        /// <param name="name">Unique action name.</param>
        /// <param name="type">Type of the action.</param>
        /// <returns>The created or existing <see cref="InputAction"/>.</returns>
        /// <remarks>
        /// If an action with the same name already exists, the existing instance is returned.
        /// </remarks>
        public InputAction Register(string name, InputActionType type)
        {
            var existing = actions.FirstOrDefault(a => a.Name == name);

            if (existing != null)
            {
                logger.Warn($"[INPUT] Action '{name}' already exists in map '{Name}'");
                return existing;
            }

            var action = new InputAction(name, type);
            actions.Add(action);
            return action;
        }
    }
}
