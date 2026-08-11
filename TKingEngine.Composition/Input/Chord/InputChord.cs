using TKingEngine.Composition.Input.Token;

namespace TKingEngine.Composition.Input.Chord
{
    /// <summary>
    ///     📋 Value-type input combination containing a primary token
    ///     and ordered modifier tokens.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputChord"/> defines complex input patterns such as
    ///         hotkey combinations and multi-device input actions.
    ///     </para>
    ///     <para>
    ///         The final token supplied to the constructor is treated as the
    ///         primary token. All preceding tokens are treated as modifiers.
    ///     </para>
    ///     <para>
    ///         Example:
    ///         <c>CTRL + SHIFT + A</c>
    ///         becomes <c>CTRL</c> and <c>SHIFT</c> as modifiers and
    ///         <c>A</c> as the primary token.
    ///     </para>
    ///     <para>
    ///         The primary token is the trigger input while modifier tokens
    ///         must remain active for the chord to match.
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
        /// <summary>📄 Gets a read-only span containing all chord tokens.</summary>
        /// <remarks>Modifier tokens are stored first and the primary token is stored last.</remarks>
        public ReadOnlySpan<InputToken> Tokens => tokens;

        /// <summary>📄 Gets the primary trigger token of this chord.</summary>
        public InputToken PrimaryToken
            => tokens.Length > 0 ? tokens[^1] : default;

        /// <summary>📄 Gets a read-only span containing all modifier tokens.</summary>
        public ReadOnlySpan<InputToken> ModifierTokens
            => tokens.Length > 1 ? tokens.AsSpan(0, tokens.Length - 1) : ReadOnlySpan<InputToken>.Empty;

        /// <summary>📄 Gets the number of tokens contained in the chord.</summary>
        public int Count => tokens.Length;


        /// <summary>🚩 Indicates whether this chord contains multiple input tokens.</summary>
        public bool IsCombo
            => tokens.Length > 1;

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

            if (tokens.Length == 1)
            {
                this.tokens = new[]
                {
                    tokens[0]
                };

                return;
            }

            var copy = new InputToken[tokens.Length - 1];

            Array.Copy(
                tokens,
                0,
                copy,
                0,
                tokens.Length - 1
            );

            Array.Sort(copy, Compare);

            this.tokens = new InputToken[tokens.Length];

            Array.Copy(
                copy,
                0,
                this.tokens,
                0,
                copy.Length
            );

            // Primary token always remains last.
            this.tokens[^1] = tokens[^1];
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
