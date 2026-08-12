using TKingEngine.Abstractions.Module.Input.Action.Type;

using TKingEngine.Composition.Input.Token;

namespace TKingEngine.Composition.Input.Chord
{
    /// <summary>
    ///     📋 Value-type input combination containing a primary token,
    ///     ordered modifier tokens, and a trigger type assigned to the primary token.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputChord"/> defines complex input patterns such as
    ///         hotkey combinations and multi-device input actions.
    ///     </para>
    ///
    ///     <para>
    ///         The final token supplied to the constructor is treated as the
    ///         primary token. All preceding tokens are treated as modifiers.
    ///     </para>
    ///
    ///     <para>
    ///         Modifier tokens are implicitly evaluated as held inputs while
    ///         <see cref="TriggerType"/> defines the required state of the primary token.
    ///     </para>
    ///
    ///     <para>
    ///         Example:
    ///         <c>CTRL + SHIFT + A</c>
    ///         with <see cref="InputActionType.Pressed"/> becomes:
    ///         <c>CTRL = Held</c>,
    ///         <c>SHIFT = Held</c>,
    ///         <c>A = Pressed</c>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputToken"/>
    ///         <seealso cref="InputActionType"/>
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
        /// <summary>📄 Gets the number of tokens contained in the chord.</summary>
        public int Count => tokens.Length;

        /// <summary>📄 Gets a read-only span containing all chord tokens.</summary>
        /// <remarks>Modifier tokens are stored first and the primary token is stored last.</remarks>
        public ReadOnlySpan<InputToken> Tokens => tokens;

        /// <summary>📄 Gets the primary trigger token of this chord.</summary>
        public InputToken PrimaryToken
            => tokens.Length > 0
            ? tokens[^1]
            : default;

        /// <summary>📄 Gets a read-only span containing all modifier tokens.</summary>
        public ReadOnlySpan<InputToken> ModifierTokens
            => tokens.Length > 1
            ? tokens.AsSpan(0, tokens.Length - 1)
            : ReadOnlySpan<InputToken>.Empty;

        /// <summary>📄 Gets the trigger behavior assigned to the primary token.</summary>
        public InputActionType TriggerType { get; }

        /// <summary>🚩 Indicates whether this chord contains multiple input tokens.</summary>
        public bool IsCombo
            => tokens.Length > 1;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputChord"/> struct.
        /// </summary>
        /// <param name="triggerType">🏷️ <i>Trigger behavior applied to the primary token.</i></param>
        /// <param name="tokens">⚙️ <i>Input tokens where the final token becomes the primary token.</i></param>
        public InputChord(
            InputActionType     triggerType,
            params InputToken[] tokens
            )
        {
            TriggerType = triggerType;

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
            this.tokens = new InputToken[tokens.Length];

            Array.Copy(
                modifiers,
                0,
                this.tokens,
                0,
                modifiers.Length
            );

            // ═══ Primary token always remains last.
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
                ? deviceCompare
                : a.Code.CompareTo(b.Code);
        }
    }
}
