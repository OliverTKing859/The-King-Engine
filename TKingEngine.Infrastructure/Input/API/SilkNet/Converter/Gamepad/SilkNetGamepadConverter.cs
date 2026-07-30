using Silk.NET.Input;

using System.Collections.Frozen;
using System.Collections.Generic;

using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Gamepad
{
    /// <summary>
    ///     🛠️ Static conversion utility responsible for mapping <b>Silk.NET gamepad buttons</b>
    ///     to standardized engine <see cref="GamepadButton"/> values.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides a deterministic translation layer between Silk.NET gamepad
    ///         button identifiers and the engine's internal gamepad representation.
    ///     </para>
    ///     <para>
    ///         Eliminates layout discrepancy overhead by projecting backend identifiers into
    ///         a predictable engine schema during runtime processing.
    ///     </para>
    /// </remarks>
    internal static class SilkNetGamepadConverter
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Immutable lookup dictionary for gamepad button conversions.</i></summary>
        private static readonly FrozenDictionary<ButtonName, GamepadButton> Map = Build();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONVERSION API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Converts a Silk.NET <see cref="ButtonName"/> into an engine <see cref="GamepadButton"/>.
        /// </summary>
        /// <param name="name">🎮 <i>The Silk.NET gamepad button name to translate.</i></param>
        /// <returns>
        ///     The mapped <see cref="GamepadButton"/> value if supported; otherwise, <see langword="null"/>.
        /// </returns>
        internal static GamepadButton? Convert(ButtonName name)
        {
            return Map.TryGetValue(name, out var value)
                ? value : null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD MAP
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Constructs the immutable frozen dictionary used for high-performance button lookups.
        /// </summary>
        /// <returns>An immutable lookup table containing button mappings.</returns>
        private static FrozenDictionary<ButtonName, GamepadButton> Build()
        {
            var dict = new Dictionary<ButtonName, GamepadButton>();

            foreach (var (k, v) in GetMappings())
                dict[k] = v;

            return dict.ToFrozenDictionary();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MAPPING SOURCE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Provides all supported mappings between Silk.NET button identifiers and engine gamepad buttons.
        /// </summary>
        /// <returns>An enumerable sequence of mapped gamepad button pairings.</returns>
        private static IEnumerable<(ButtonName, GamepadButton)> GetMappings()
        {
            // ═══ Face buttons (Xbox layout)
            yield return (ButtonName.A, GamepadButton.A);
            yield return (ButtonName.B, GamepadButton.B);
            yield return (ButtonName.X, GamepadButton.X);
            yield return (ButtonName.Y, GamepadButton.Y);

            // ═══ Shoulder buttons
            yield return (ButtonName.LeftBumper,  GamepadButton.LeftBumper);
            yield return (ButtonName.RightBumper, GamepadButton.RightBumper);

            // ═══ Stick buttons
            yield return (ButtonName.LeftStick,  GamepadButton.LeftStick);
            yield return (ButtonName.RightStick, GamepadButton.RightStick);

            // ═══ D-Pad
            yield return (ButtonName.DPadUp,    GamepadButton.DPadUp);
            yield return (ButtonName.DPadDown,  GamepadButton.DPadDown);
            yield return (ButtonName.DPadLeft,  GamepadButton.DPadLeft);
            yield return (ButtonName.DPadRight, GamepadButton.DPadRight);

            // ═══ System
            yield return (ButtonName.Start, GamepadButton.Start);
            yield return (ButtonName.Back,  GamepadButton.Back);
            yield return (ButtonName.Home,  GamepadButton.Guide);
        }
    }
}
