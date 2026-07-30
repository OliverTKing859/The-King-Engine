using TKingEngine.Abstractions.Module.Input.Context;

namespace TKingEngine.Modules.Input.Context
{
    /// <summary>
    ///     🧭 Groups a set of action map names under a single named input context.
    /// </summary>
    /// <remarks>
    ///     An input context defines a logical state of the input system
    ///     (e.g. Gameplay, UI, Dialogue) and controls which action maps
    ///     are active at runtime.
    ///
    ///     When a context is enabled or disabled, all associated maps
    ///     are activated or deactivated together through the input pipeline.
    /// </remarks>
    internal sealed class InputContext :IInputContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ 📦 Collection of registered action map names
        private readonly List<string> mapNames;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name { get; }

        /// <inheritdoc />
        public IReadOnlyList<string> MapNames
            => mapNames;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧭 Creates a new input context with a set of associated action maps.
        /// </summary>
        /// <param name="name">🧭 Unique name of the context (e.g. "Gameplay", "UI").</param>
        /// <param name="mapNames">📦 Collection of action map names controlled by this context.</param>
        public InputContext(
            string              name,
            IEnumerable<string> mapNames
            )
        {
            Name          = name;
            this.mapNames = new List<string>(mapNames);
        }
    }
}
