namespace TKingEngine.Abstractions.Module.Input.Composition
{
    /// <summary>
    ///     📋 Value-type input combination containing a primary token
    ///     and ordered modifier tokens.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputChord"/> defines complex input patterns such as hotkey combinations
    ///         (e.g., CTRL + C) or multi-device input actions.
    ///     </para>
    ///     <para>
    ///         Designed for efficient repeated evaluation after construction.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputToken"/>
    ///     </para>
    /// </remarks>
    public readonly record struct InputChord
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Array of sorted modifier tokens required for chord activation.</i></summary>
        private readonly InputToken[] modifiers;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the primary input token required to trigger the chord.</summary>
        public InputToken Main { get; }

        /// <summary>📄 Gets a read-only span view over the modifier tokens.</summary>
        public ReadOnlySpan<InputToken> Modifiers => modifiers;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputChord"/> struct with main and modifier tokens.
        /// </summary>
        /// <param name="main">Primary input token that completes the chord execution.</param>
        /// <param name="modifiers">Optional array of modifier tokens that must be held active.</param>
        public InputChord(
                   InputToken   main,
            params InputToken[] modifiers
            )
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Compares two input tokens deterministically by device type and code.</i></summary>
        private static int Compare(
            InputToken a,
            InputToken b
            )
        {
            int deviceCompare = a.Device.CompareTo(b.Device);

            return deviceCompare != 0
                ? deviceCompare
                : a.Code.CompareTo(b.Code);
        }
    }
}
