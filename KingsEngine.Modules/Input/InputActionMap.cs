using TKingEngine.Abstractions.Engine.Core.Logger;
using TKingEngine.Abstractions.Input.Enums.ActionType;

namespace TKingEngine.Modules.Input
{
    public sealed class InputActionMap
    {
        // ════════════════════════════════════════════════════════════
        // CORE
        // ════════════════════════════════════════════════════════════
        public string Name { get; }

        public bool Enabled { get; private set; } = true;

        public int Priority { get; }

        private readonly List<InputAction> actions = new();

        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public InputActionMap(string name, ILogger logger, int priority = 0)
        {
            Name = name;
            Priority = priority;

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // ACTION MANAGEMENT
        // ════════════════════════════════════════════════════════════
        public InputActionMap Add(InputAction action)
        {
            actions.Add(action);
            return this;
        }

        public InputActionMap AddRange(IEnumerable<InputAction> inputActions)
        {
            actions.AddRange(inputActions);
            return this;
        }

        public InputAction? GetAction(string name)
            => actions.FirstOrDefault(a => a.Name == name);

        // ════════════════════════════════════════════════════════════
        // STATE CONTROL
        // ════════════════════════════════════════════════════════════
        public void Enable() => Enabled = true;

        public void Disable() => Enabled = false;

        public void SetEnabled(bool value) => Enabled = value;

        // ════════════════════════════════════════════════════════════
        // UPDATE (called by Registry)
        // ════════════════════════════════════════════════════════════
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
        // REGISTER
        // ════════════════════════════════════════════════════════════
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