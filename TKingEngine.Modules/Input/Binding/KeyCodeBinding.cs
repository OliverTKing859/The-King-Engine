using TKingEngine.Abstractions.Input.Chord;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Enums.Keyboard;

namespace TKingEngine.Modules.Input.Binding
{
    /// <summary>
    /// Represents a keyboard-based input binding consisting of a primary key and optional modifier keys.
    /// This binding is evaluated through <see cref="InputAnalyzer"/> and acts as a high-level abstraction
    /// for gameplay actions.
    /// </summary>
    /// <remarks>
    /// Part of the Input Binding System inside <see cref="TKingEngine.Modules.Input.Binding"/>.
    /// Designed for deterministic input evaluation and future rebinding support.
    /// </remarks>
    public sealed class KeyCodeBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Primary key of this binding.
        /// </summary>
        public KeyCode Key { get; }

        /// <summary>
        /// Optional modifier keys required to activate this binding.
        /// </summary>
        public KeyCode[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new keyboard binding with optional modifiers.
        /// </summary>
        /// <param name="key">Main trigger key.</param>
        /// <param name="modifiers">Optional modifier keys (CTRL, SHIFT, ALT, etc.).</param>
        public KeyCodeBinding(KeyCode key, params KeyCode[] modifiers)
        {
            Key = key;
            Modifiers = modifiers;
        }

        // ════════════════════════════════════════════════════════════
        // INPUT EVALUATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsPressed(InputAnalyzer analyzer)
            => analyzer.IsPressed(MainToken()) && ModifiersDown(analyzer);

        /// <inheritdoc />
        public override bool IsHeld(InputAnalyzer analyzer)
            => analyzer.IsDown(MainToken()) && ModifiersDown(analyzer);

        /// <inheritdoc />
        public override bool IsReleased(InputAnalyzer analyzer)
            => analyzer.IsPressed(MainToken()) && ModifiersDown(analyzer);

        /// <inheritdoc />
        public override string Serialize()
            => $"Key:{string.Join("+", Modifiers.Append(Key))}";

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks if all modifier keys are currently active.
        /// </summary>
        /// <param name="analyzer">The input analyzer to use for checking the state.</param>
        /// <returns><c>true</c> if all modifier keys are active.</returns>
        private bool ModifiersDown(InputAnalyzer analyzer)
        {
            return Modifiers.All(m =>
                analyzer.IsDown(new InputToken(InputDeviceType.Keyboard, (int)m)));
        }

        /// <summary>
        /// Creates an <see cref="InputToken"/> representing the main key.
        /// </summary>
        /// <returns>The <see cref="InputToken"/> for the main key.</returns>
        private InputToken MainToken()
            => new(InputDeviceType.Keyboard, (int)Key);
    }
}
