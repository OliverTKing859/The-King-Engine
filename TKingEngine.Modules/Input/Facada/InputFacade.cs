
/*
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Handle;
using TKingEngine.Modules.Input.Actions;
using TKingEngine.Modules.Input.Registry;

namespace TKingEngine.Modules.Input.Facada
{
    public sealed class InputFacade
    {
        private readonly ILogger logger;

        private readonly InputRegistry registry;

        private readonly Dictionary<int, InputAction?> cache = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public InputFacade(InputRegistry registry, ILogger logger)
        {
            this.registry = registry;
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // STRING API (CURRENT)
        // ════════════════════════════════════════════════════════════
        public void NewFrame()
        {
            cache.Clear();
        }

        // ════════════════════════════════════════════════════════════
        // STRING API (CURRENT)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(InputActionHandle handle)
            => Get(handle)?.JustPressed == true;

        /// <inheritdoc />
        public bool IsActionHeld(InputActionHandle handle)
            => Get(handle)?.IsHeld == true;

        /// <inheritdoc />
        public bool IsActionReleased(InputActionHandle handle)
            => Get(handle)?.JustReleased == true;

        public bool IsActionDoublePressed(InputActionHandle handle)
            => Get(handle)?.IsDoublePressed == true;

        public bool IsActionLongPressed(InputActionHandle handle)
            => Get(handle)?.IsLongPressed == true;

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        private InputAction? Get(InputActionHandle handle)
        {
            if (cache.TryGetValue(handle.Id, out var action))
                return action;

            action = registry.GetAction(handle);

            cache[handle.Id] = action;

            return action;
        }
    }
}
*/