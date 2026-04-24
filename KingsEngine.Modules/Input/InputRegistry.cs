using TKingEngine.Abstractions.Engine.Core.Logger;
using TKingEngine.Abstractions.Input;
using TKingEngine.Abstractions.Input.Enums.ActionType;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Keyboard;

namespace TKingEngine.Modules.Input
{
    public sealed class InputRegistry
    {
        // ════════════════════════════════════════════════════════════
        // STORAGE
        // ════════════════════════════════════════════════════════════
        private readonly Dictionary<string, InputActionMap> maps = new();

        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public InputRegistry(ILogger logger)
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════
        public InputActionMap CreateMap(string name, int priority = 0)
        {
            if (maps.ContainsKey(name))
            {
                logger.Warn($"[INPUT] Map '{name}' already exists");
                return maps[name];
            }

            var map = new InputActionMap(name, logger, priority);
            maps[name] = map;
            return map;
        }

        public InputActionMap? GetMap(string name)
            => maps.TryGetValue(name, out var map) ? map : null;

        // ════════════════════════════════════════════════════════════
        // UPDATE LOOP
        // ════════════════════════════════════════════════════════════
        internal void Process(InputAnalyzer analyzer)
        {
            foreach (var map in maps.Values
                .Where(m => m.Enabled)
                    .OrderByDescending(m => m.Priority))
            {
                map.Evaluate(analyzer);
            }
        }

        public void Clear() => maps.Clear();

        // ════════════════════════════════════════════════════════════
        // ENGINE DEFAULTS (CLEANED)
        // ════════════════════════════════════════════════════════════
        public void RegisterEngineDefault()
        {
            var map = CreateMap("Engine", priority: 100);

            map.Register("ToggleCursorLock", InputActionType.Pressed)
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

            logger.Info("[INPUT] Engine default map registered");
        }

        // ════════════════════════════════════════════════════════════
        // GET ACTION
        // ════════════════════════════════════════════════════════════
        public InputAction? GetAction(string name)
        {
            foreach (var map in maps.Values)
            {
                var action = map.GetAction(name);
                if (action != null)
                    return action;
            }

            return null;
        }
    }
}