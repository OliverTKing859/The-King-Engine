namespace TKingEngine.Abstractions.Input.Chord
{
    /// <summary>
    /// Represents a composed input consisting of a main token and optional modifier tokens.
    /// </summary>
    /// <remarks>
    /// An <see cref="InputChord"/> is used to define complex input bindings such as
    /// key combinations (e.g. CTRL + C) or multi-device interactions.
    ///
    /// This structure is immutable and optimized for value-type comparisons.
    /// Part of the Abstraction Layer (<see cref="TKingEngine.Abstractions"/>).
    /// </remarks>
    public readonly record struct InputChord
    {
        /// <summary>
        /// Gets the primary input token that triggers the chord.
        /// </summary>
        public InputToken Main { get; }

        /// <summary>
        /// Gets the collection of modifier tokens required for this chord.
        /// </summary>
        public IReadOnlyList<InputToken> Modifiers { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputChord"/> struct.
        /// </summary>
        /// <param name="main">The primary input token.</param>
        /// <param name="modifiers">Optional modifier tokens required for activation.</param>
        public InputChord(InputToken main, params InputToken[] modifiers)
        {
            Main = main;
            Modifiers = modifiers ?? Array.Empty<InputToken>();
        }
    }
}
