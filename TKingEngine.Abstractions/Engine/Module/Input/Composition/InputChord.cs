namespace TKingEngine.Abstractions.Engine.Module.Input.Composition
{
    /// <summary>
    /// Represents a composed input consisting of a main token and optional modifier tokens.
    /// </summary>
    /// <remarks>
    /// An <see cref="InputChord"/> is used to define complex input bindings such as
    /// key combinations (e.g. CTRL + C) or multi-device interactions.
    ///
    /// This structure is immutable and optimized for value-type comparisons.
    /// Part of the Abstraction Layer (<see cref="Abstractions"/>).
    /// </remarks>
    public readonly record struct InputChord
    {
        /// <summary>
        /// Gets the collection of modifier tokens required for this chord.
        /// </summary>
        private readonly InputToken[] modifiers;

        /// <summary>
        /// Gets the primary input token that triggers the chord.
        /// </summary>
        public InputToken Main { get; }


        public ReadOnlySpan<InputToken> Modifiers => modifiers;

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

            if (modifiers is null || modifiers.Length == 0)
            {
                this.modifiers = Array.Empty<InputToken>();
                return;
            }

            var copy = (InputToken[])modifiers.Clone();
            Array.Sort(copy, Compare);

            this.modifiers = copy;
        }

        // ════════════════════════════════════════════════════════════
        private static int Compare(InputToken a, InputToken b)
        {
            int deviceCompare = a.Device.CompareTo(b.Device);

            return deviceCompare != 0
                ? deviceCompare
                : a.Code.CompareTo(b.Code);
        }
    }
}
