namespace TKingEngine.Modules.Input.Map.Set
{
    /// <summary>
    ///     🧱 <b>Immutable input context definition</b> containing the action maps
    ///     permitted for input evaluation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 The input context stores the <b>static identifiers</b> of the action
    ///         maps associated with the context.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 The stored map identifiers are copied during construction and exposed
    ///         through <see cref="MapNames" /> as a read-only collection.
    ///     </para>
    ///
    ///     <para>
    ///         🩷 The class contains no activation or runtime input state.
    ///         Context activation and runtime state are handled by the corresponding
    ///         input map management system.
    ///     </para>
    ///
    ///     <para>
    ///         🤝 Implements <see cref="IInputMapSet" /> as the internal contract
    ///         for input context definitions.
    ///     </para>
    /// </remarks>
    internal sealed class InputMapSet : IInputMapSet
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Copied collection of action map identifiers permitted by the context.</i></summary>
        private readonly string[] _mapNames;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name { get; }

        /// <inheritdoc />
        public IReadOnlyList<string> MapNames
            => _mapNames;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new <see cref="InputMapSet" /> with a context name
        ///     and its associated action map identifiers.
        /// </summary>
        /// <param name="name">📄 <i>Unique identifier of the input context.</i></param>
        /// <param name="mapNames">📦 <i>Action map identifiers permitted by the input context.</i></param>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="name" /> or an action map identifier is null,
        ///     empty, or consists only of whitespace.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="mapNames" /> is null.
        /// </exception>
        public InputMapSet(string name, IEnumerable<string> mapNames)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(mapNames);

            var names = mapNames.ToArray();

            for (int i = 0; i < names.Length; i++)
                ArgumentException.ThrowIfNullOrWhiteSpace(names[i]);

            Name           = name;
            this._mapNames = names;
        }
    }
}
