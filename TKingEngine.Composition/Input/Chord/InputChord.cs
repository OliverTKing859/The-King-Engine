using TKingEngine.Composition.Input.Token;

namespace TKingEngine.Composition.Input.Chord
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
        private readonly InputToken[] tokens;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Gets a read-only span view over the modifier tokens.</summary>
        public ReadOnlySpan<InputToken> Tokens => tokens;

        /// <summary>📄 Gets the number of tokens contained in the chord.</summary>
        public int Count => tokens.Length;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputChord"/> struct with main and modifier tokens.
        /// </summary>
        /// <param name="tokens">Input tokens that must be active for the chord to match.</param>
        public InputChord(params InputToken[] tokens)
        {
            if (tokens is null || tokens.Length == 0)
            {
                this.tokens = Array.Empty<InputToken>();
                return;
            }

            var copy = (InputToken[])tokens.Clone();
            
            Array.Sort(copy, Compare);

            this.tokens = copy;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // COMPARISON
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Compares two input tokens deterministically by device type and code.</i></summary>
        private static int Compare(
            InputToken a,
            InputToken b
            )
        {
            int deviceCompare = a.Device.CompareTo(b.Device);

            return deviceCompare != 0
                ? deviceCompare : a.Code.CompareTo(b.Code);
        }
    }
}
