using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Input;
using TKingEngine.Abstractions.Input.Context.Handle;

using TKingEngine.Modules.Input.Registry;

namespace TKingEngine.Modules.Input.Context
{
    /// <summary>
    /// Manages input contexts and coordinates activation/deactivation
    /// of associated input action maps.
    /// </summary>
    /// <remarks>
    /// The context manager acts as the bridge between high-level gameplay
    /// state and the input registry. It ensures that only relevant input
    /// maps are active depending on the current game state.
    /// </remarks>
    public sealed class InputContextManager : IInputContextService
    {
        // ═══ Engine Logger
        private readonly ILogger logger;
        // ═══ Engine Input Registry
        private readonly InputRegistry registry;
        // ═══ Field (add to fields section)
        private readonly Dictionary<InputContextHandle, InputContext> contexts = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputContextManager"/> class.
        /// </summary>
        /// <param name="registry">
        /// Input registry used to enable or disable action maps.
        /// </param>
        /// <param name="logger">
        /// Engine logger used for diagnostics and context state tracking.
        /// </param>
        public InputContextManager(
            InputRegistry registry,
            ILogger logger
            )
        {
            this.logger = logger;
            this.registry = registry;
        }

        // ════════════════════════════════════════════════════════════
        // IINPUTREGISTRY - CONTEXT SYSTEM
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void RegisterContext(InputContextHandle handle, params string[] mapNames)
        {
            if (contexts.ContainsKey(handle))
            {
                logger.Warn("INPUT", $"Context '{handle.Name}' already registered – skipping");
                return;
            }

            var context = new InputContext(handle.Name, mapNames);
            contexts[handle] = context;

            logger.Debug("INPUT", $"Context '{handle.Name}' registered with maps: [{string.Join(", ", mapNames)}]");
        }

        // ════════════════════════════════════════════════════════════
        // IINPUT – CONTEXT SWITCHING
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void EnableContext(InputContextHandle handle)
        {
            if (!contexts.TryGetValue(handle, out var context))
            {
                logger.Warn("INPUT", $"EnableContext: context '{handle.Name}' not found");
                return;
            }

            var mapNames = context.MapNames;

            for (int i = 0; i < mapNames.Count; i++)
            {
                var map = registry.GetMap(mapNames[i]);

                if (map is null)
                {
                    logger.Warn("INPUT", $"EnableContext '{handle.Name}': map '{mapNames[i]}' not found");
                    continue;
                }

                map.Enable();
            }

            logger.Debug("INPUT", $"Context '{handle.Name}' enabled");
        }

        /// <inheritdoc />
        public void DisableContext(InputContextHandle handle)
        {
            if (!contexts.TryGetValue(handle, out var context))
            {
                logger.Warn("INPUT", $"DisableContext: context '{handle.Name}' not found");
                return;
            }

            var mapNames = context.MapNames;

            for (int i = 0; i < mapNames.Count; i++)
            {
                var map = registry.GetMap(mapNames[i]);

                if (map is null)
                {
                    logger.Warn("INPUT", $"DisableContext '{handle.Name}': map '{mapNames[i]}' not found");
                    continue;
                }

                map.Disable();
            }

            logger.Debug("INPUT", $"Context '{handle.Name}' disabled");
        }
    }
}
