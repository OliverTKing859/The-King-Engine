using Silk.NET.Input;

using System.Collections.Frozen;
using System.Collections.Generic;

using TKingEngine.API.Module.Input.Mapping.Gamepad;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Gamepad
{
    /// <summary>
    ///     🛠️ Static conversion utility mapping <b>Silk.NET gamepad buttons</b>
    ///     to engine-specific <see cref="GamepadButton"/> values.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Provides the conversion boundary between Silk.NET gamepad button
    ///         identifiers and the engine's gamepad mapping abstraction.
    ///     </para>
    ///     <para>
    ///         📦 Maintains the supported button mappings in a frozen lookup table
    ///         for deterministic conversion during runtime input processing.
    ///     </para>
    /// </remarks>
    internal static class SilkNetGamepadConverter
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Frozen lookup table mapping Silk.NET gamepad buttons to engine gamepad buttons.</i></summary>
        private static readonly FrozenDictionary<ButtonName, GamepadButton> Map = Build();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONVERSION API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Attempts to map a Silk.NET <see cref="ButtonName"/>
        ///     to an engine <see cref="GamepadButton"/>.
        /// </summary>
        /// <param name="button">🎮 <i>The Silk.NET gamepad button identifier to convert.</i></param>
        /// <param name="value">
        ///     🎯 <i>The mapped engine gamepad button when a mapping exists; otherwise the default value.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> when the button has a defined engine mapping;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool TryConvert(ButtonName button, out GamepadButton value)
            => Map.TryGetValue(button, out value);

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD MAP
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Builds the frozen lookup table containing the defined gamepad button mappings.
        /// </summary>
        /// <returns>
        ///     A <see cref="FrozenDictionary{TKey, TValue}"/> containing the
        ///     Silk.NET-to-engine gamepad button mappings.
        /// </returns>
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
        ///     🗺️ Provides the defined mappings between Silk.NET gamepad button identifiers
        ///     and engine <see cref="GamepadButton"/> values.
        /// </summary>
        /// <returns>
        ///     An enumerable sequence containing the supported gamepad button mapping pairs.
        /// </returns>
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
