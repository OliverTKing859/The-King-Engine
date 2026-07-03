using Silk.NET.Input;

using System.Collections.Frozen;
using System.Collections.Generic;

using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Gamepad
{
    /// <summary>
    ///     ⚙️ Converts Silk.NET gamepad inputs into engine-specific GamepadButton values.
    /// </summary>
    /// <remarks>
    ///     Provides a deterministic mapping layer between vendor-specific controller layouts
    ///     (Xbox, PlayStation, generic HID devices) and the engine abstraction layer.
    ///
    ///     This ensures input consistency across all supported hardware.
    /// </remarks>
    internal static class SilkNetGamepadConverter
    {
        // ════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════
        private static readonly FrozenDictionary<ButtonName, GamepadButton> Map = Build();

        /// <summary>
        ///     Converts a Silk.NET ButtonName into the engine GamepadButton equivalent.
        /// </summary>
        /// <param name="name">The Silk.NET button name.</param>
        /// <returns>Mapped GamepadButton or null if unsupported.</returns>
        internal static GamepadButton? Convert(ButtonName name)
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
