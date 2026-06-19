using Silk.NET.Input;

using System.Collections.Frozen;
using System.Collections.Generic;
using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Gamepad;

namespace TKingEngine.Infrastructure.Input.SilkNet.Converter.Gamepad
{
    /// <summary>
    ///     Provides a unified abstraction layer for all supported controller layouts independent of vendor-specific button naming.
    ///     (Xbox, PlayStation, generic HID devices).
    /// </summary>
    /// <remarks>
    ///     Provides a deterministic mapping layer between Silk.NET gamepad inputs
    ///     and engine-specific GamepadButton values.
    /// </remarks>
    public static class GamepadConverter
    {
        // ════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════
        private static readonly FrozenDictionary<ButtonName, GamepadButton> Map = Build();

        /// <summary>
        ///     Converts a Silk.NET ButtonName into the engine GamepadButton equivalent.
        ///     Returns null if no mapping exists.
        /// </summary>
        /// <param name="name">The Silk.NET button name.</param>
        /// <returns>
        ///     Matching GamepadButton or null if unsupported.
        /// </returns>
        public static GamepadButton? Convert(ButtonName name)
        {
            return Map.TryGetValue(name, out var value)
                ? value
                : null;
        }
        
        // ════════════════════════════════════════════════════════════
        // BUILD MAP
        // ════════════════════════════════════════════════════════════
        private static FrozenDictionary<ButtonName, GamepadButton> Build()
        {
            var dict = new Dictionary<ButtonName, GamepadButton>();

            foreach (var (k, v) in GetMappings())
                dict[k] = v;

            return dict.ToFrozenDictionary();
        }
        
        // ════════════════════════════════════════════════════════════
        // MAPPING SOURCE
        // ════════════════════════════════════════════════════════════
        private static IEnumerable<(ButtonName, GamepadButton)> GetMappings()
        {
            // ═══ Face buttons (Xbox layout)
            yield return (ButtonName.A, GamepadButton.A);
            yield return (ButtonName.B, GamepadButton.B);
            yield return (ButtonName.X, GamepadButton.X);
            yield return (ButtonName.Y, GamepadButton.Y);

            // ═══ Shoulder buttons
            yield return (ButtonName.LeftBumper, GamepadButton.LeftBumper);
            yield return (ButtonName.RightBumper, GamepadButton.RightBumper);

            // ═══ Stick buttons
            yield return (ButtonName.LeftStick, GamepadButton.LeftStick);
            yield return (ButtonName.RightStick, GamepadButton.RightStick);

            // ═══ D-Pad
            yield return (ButtonName.DPadUp, GamepadButton.DPadUp);
            yield return (ButtonName.DPadDown, GamepadButton.DPadDown);
            yield return (ButtonName.DPadLeft, GamepadButton.DPadLeft);
            yield return (ButtonName.DPadRight, GamepadButton.DPadRight);

            // ═══ System
            yield return (ButtonName.Start, GamepadButton.Start);
            yield return (ButtonName.Back, GamepadButton.Back);
            yield return (ButtonName.Home, GamepadButton.Guide);
        }
    }
}
