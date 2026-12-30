using TKingEngine.API.Module.Input.Action.Type;

using TKingEngine.Modules.Input.Composition.Token;

namespace TKingEngine.Modules.Input.Composition.Chord
{
    /// <summary>
    ///     📋 Immutable value type representing a composed input combination
    ///     with modifier tokens and a primary trigger token.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🗺️ An <see cref="InputChord"/> represents a composed input pattern
    ///         consisting of zero or more modifier tokens and one primary token.
    ///     </para>
    ///
    ///     <para>
    ///         The final token supplied to the constructor is always retained as
    ///         the <b>primary token</b>. All preceding tokens are treated as
    ///         <b>modifier tokens</b> and are sorted deterministically.
    ///     </para>
    ///
    ///     <para>
    ///         The <see cref="TriggerType"/> defines the required trigger behavior
    ///         of the primary token, while modifier tokens form the remaining
    ///         input requirements of the chord.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 <i>For example, a chord composed as
    ///         <c>CTRL + SHIFT + A</c> stores <c>CTRL</c> and <c>SHIFT</c>
    ///         as modifiers and <c>A</c> as the primary token.</i>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="InputToken"/>
    ///         <seealso cref="InputActionType"/>
    ///     </para>
    /// </remarks>
    internal readonly record struct InputChord
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Ordered collection of modifier and primary input tokens.</i></summary>
        private readonly InputToken[] _tokens;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Gets the number of input tokens contained in the chord.</summary>
        public int Count => _tokens.Length;

        /// <summary>
        ///     📦 Gets a read-only span containing all input tokens in chord order.
        /// </summary>
        /// <remarks>
        ///     Modifier tokens are stored first and the primary token is stored last.
        /// </remarks>
        public ReadOnlySpan<InputToken> Tokens => _tokens;

        /// <summary>📦 Gets the primary trigger token of the chord.</summary>
        public InputToken PrimaryToken
            => _tokens.Length > 0
            ? _tokens[^1]
            : default;

        /// <summary>
        ///     📦 Gets a read-only span containing the modifier tokens
        ///     preceding the primary token.
        /// </summary>
        public ReadOnlySpan<InputToken> ModifierTokens
            => _tokens.Length > 1
            ? _tokens.AsSpan(0, _tokens.Length - 1)
            : ReadOnlySpan<InputToken>.Empty;

        /// <summary>📄 Gets the trigger behavior assigned to the primary token.</summary>
        public InputActionType TriggerType { get; }

        /// <summary>🚩 Indicates whether the chord contains more than one input token.</summary>
        public bool IsCombo
            => _tokens.Length > 1;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputChord"/> struct.
        /// </summary>
        /// <param name="triggerType">🏷️ <i>Trigger behavior assigned to the primary token.</i></param>
        /// <param name="tokens">
        ///     📦 <i>Input tokens whose final element becomes the primary token
        ///     and whose preceding elements become modifiers.</i>
        /// </param>
        public InputChord(InputActionType triggerType, params InputToken[] tokens)
        {
            TriggerType = triggerType;

            if (tokens is null || tokens.Length == 0)
            {
                this._tokens = Array.Empty<InputToken>();

                return;
            }

            if (tokens.Length == 1)
            {
                this._tokens = new[]
                {
                    tokens[0]
                };

                return;
            }

            // ═══ Modifier tokens are sorted independently.
            var modifiers = new InputToken[tokens.Length - 1];

            Array.Copy(
                tokens,
                0,
                modifiers,
                0,
                tokens.Length - 1
                );

            Array.Sort(modifiers, Compare);

            // ═══ Rebuild chord while preserving primary token as final element.
            this._tokens = new InputToken[tokens.Length];

            Array.Copy(
                modifiers,
                0,
                this._tokens,
                0,
                modifiers.Length
                );

            // ═══ Primary token always remains last.
            this._tokens[^1] = tokens[^1];
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // COMPARISON
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 <i>Compares two input tokens deterministically by device category
        ///     and device-specific code.</i>
        /// </summary>
        /// <param name="a">📦 <i>First input token to compare.</i></param>
        /// <param name="b">📦 <i>Second input token to compare.</i></param>
        /// <returns>
        ///     <i>A comparison result based first on device category and then on input code.</i>
        /// </returns>
        private static int Compare(InputToken a, InputToken b)
        {
            int deviceCompare = a.Device.CompareTo(b.Device);

            return deviceCompare != 0
                ? deviceCompare
                : a.Code.CompareTo(b.Code);
        }
    }
}
