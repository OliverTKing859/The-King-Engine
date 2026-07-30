using TKingEngine.Abstractions.Module.Input.Context;

namespace TKingEngine.Modules.Input.Context
{
    /// <summary>
    ///     🗺️ <b>Internal container</b> grouping action map identifiers under a named input context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Represents a registered input context definition used by the context management service.
    ///         Activation and deactivation are performed externally through <see cref="InputContextManager"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputContext"/>
    ///         <seealso cref="InputContextManager"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputContext :IInputContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Collection of registered action map names.</i></summary>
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
        ///     🐣 Initializes a new instance of the <see cref="InputContext"/> class
        ///     with a specific context identifier and its controlled action map names.
        /// </summary>
        /// <param name="name">📄 <i>Display and lookup name of this context definition.</i></param>
        /// <param name="mapNames">📦 <i>Collection of action map names associated with this context.</i></param>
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
