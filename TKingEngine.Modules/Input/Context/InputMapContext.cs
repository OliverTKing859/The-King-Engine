using TKingEngine.Abstractions.Module.Input.Context;

namespace TKingEngine.Modules.Input.Context
{
    /// <summary>
    ///     🗺️ <b>Internal immutable definition</b> of an input context whitelist.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Stores the static set of action map identifiers permitted by the context.
    ///     </para>
    ///     <para>
    ///         The context does not contain activation state. Runtime input state is
    ///         controlled by <see cref="InputMapContextManager" /> and applied by the registry.
    ///     </para>
    /// </remarks>
    internal sealed class InputMapContext : IInputMapContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Immutable collection of allowed action map identifiers.</i></summary>
        private readonly string[] mapNames;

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
        ///     🐣 Initializes a new immutable input context definition.
        /// </summary>
        /// <param name="name">📄 <i>Unique identifier of the input context.</i></param>
        /// <param name="mapNames">📦 <i>Action map identifiers associated with the context.</i></param>
        /// <exception cref="ArgumentException">
        ///     Thrown when the context name or one of the map names is invalid.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="mapNames"/> is null.
        /// </exception>
        public InputMapContext(
            string              name,
            IEnumerable<string> mapNames
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(mapNames);

            var names = mapNames.ToArray();

            for (int i = 0; i < names.Length; i++)
                ArgumentException.ThrowIfNullOrWhiteSpace(names[i]);

            Name = name;
            this.mapNames = names;
        }
    }
}
