using Silk.NET.Input;

using TKingEngine.Abstractions.Input.Enums.Keyboard;

namespace TKingEngine.Infrastructure.Input.SilkNet.Converter.Keyboard
{
    /// <summary>
    /// Converts Silk.NET keyboard keys into engine-specific key codes.
    /// </summary>
    /// <remarks>
    /// This converter ensures full abstraction between the rendering/input backend
    /// (<see cref="Silk.NET.Input"/>) and the engine abstraction layer
    /// (<see cref="TKingEngine.Abstractions.Input.Enums.Keyboard.KeyCode"/>).
    /// </remarks>
    public static class KeyConverter
    {
        /// <summary>
        /// Converts a Silk.NET key into the internal engine key code representation.
        /// </summary>
        /// <param name="key">The Silk.NET key input.</param>
        /// <returns>
        /// Engine <see cref="KeyCode"/> if mapping exists, otherwise null.
        /// </returns>
        public static KeyCode? Convert(Key key) => key switch
        {
            // ═══ Letters A-Z
            Key.A => KeyCode.A,
            Key.B => KeyCode.B,
            Key.C => KeyCode.C,
            Key.D => KeyCode.D,
            Key.E => KeyCode.E,
            Key.F => KeyCode.F,
            Key.G => KeyCode.G,
            Key.H => KeyCode.H,
            Key.I => KeyCode.I,
            Key.J => KeyCode.J,
            Key.K => KeyCode.K,
            Key.L => KeyCode.L,
            Key.M => KeyCode.M,
            Key.N => KeyCode.N,
            Key.O => KeyCode.O,
            Key.P => KeyCode.P,
            Key.Q => KeyCode.Q,
            Key.R => KeyCode.R,
            Key.S => KeyCode.S,
            Key.T => KeyCode.T,
            Key.U => KeyCode.U,
            Key.V => KeyCode.V,
            Key.W => KeyCode.W,
            Key.X => KeyCode.X,
            Key.Y => KeyCode.Y,
            Key.Z => KeyCode.Z,

            // ═══ Number 0-9
            Key.Number0 => KeyCode.Number0,
            Key.Number1 => KeyCode.Number1,
            Key.Number2 => KeyCode.Number2,
            Key.Number3 => KeyCode.Number3,
            Key.Number4 => KeyCode.Number4,
            Key.Number5 => KeyCode.Number5,
            Key.Number6 => KeyCode.Number6,
            Key.Number7 => KeyCode.Number7,
            Key.Number8 => KeyCode.Number8,
            Key.Number9 => KeyCode.Number9,

            // ═══ Function Number F1-F12
            Key.F1 => KeyCode.F1,
            Key.F2 => KeyCode.F2,
            Key.F3 => KeyCode.F3,
            Key.F4 => KeyCode.F4,
            Key.F5 => KeyCode.F5,
            Key.F6 => KeyCode.F6,
            Key.F7 => KeyCode.F7,
            Key.F8 => KeyCode.F8,
            Key.F9 => KeyCode.F9,
            Key.F10 => KeyCode.F10,
            Key.F11 => KeyCode.F11,
            Key.F12 => KeyCode.F12,

            // ═══ Modifier keys
            Key.ShiftLeft => KeyCode.LeftShift,
            Key.ShiftRight => KeyCode.RightShift,
            Key.ControlLeft => KeyCode.LeftControl,
            Key.ControlRight => KeyCode.RightControl,
            Key.AltLeft => KeyCode.LeftAlt,
            Key.AltRight => KeyCode.RightAlt,

            // ═══ Navigation keys
            Key.Up => KeyCode.Up,
            Key.Down => KeyCode.Down,
            Key.Left => KeyCode.Left,
            Key.Right => KeyCode.Right,
            Key.Home => KeyCode.Home,
            Key.End => KeyCode.End,
            Key.PageUp => KeyCode.PageUp,
            Key.PageDown => KeyCode.PageDown,
            Key.Insert => KeyCode.Insert,
            Key.Delete => KeyCode.Delete,

            // ═══ Common special keys
            Key.Space => KeyCode.Space,
            Key.Enter => KeyCode.Enter,
            Key.Escape => KeyCode.Escape,
            Key.Tab => KeyCode.Tab,
            Key.Backspace => KeyCode.Backspace,
            Key.CapsLock => KeyCode.CapsLock,
            Key.NumLock => KeyCode.NumLock,
            Key.ScrollLock => KeyCode.ScrollLock,
            Key.PrintScreen => KeyCode.PrintScreen,
            Key.Pause => KeyCode.Pause,

            // ═══ Numpad keys
            Key.Keypad0 => KeyCode.Numpad0,
            Key.Keypad1 => KeyCode.Numpad1,
            Key.Keypad2 => KeyCode.Numpad2,
            Key.Keypad3 => KeyCode.Numpad3,
            Key.Keypad4 => KeyCode.Numpad4,
            Key.Keypad5 => KeyCode.Numpad5,
            Key.Keypad6 => KeyCode.Numpad6,
            Key.Keypad7 => KeyCode.Numpad7,
            Key.Keypad8 => KeyCode.Numpad8,
            Key.Keypad9 => KeyCode.Numpad9,
            Key.KeypadAdd => KeyCode.NumpadAdd,
            Key.KeypadSubtract => KeyCode.NumpadSubtract,
            Key.KeypadMultiply => KeyCode.NumpadMultiply,
            Key.KeypadDivide => KeyCode.NumpadDivide,
            Key.KeypadEnter => KeyCode.NumpadEnter,
            Key.KeypadDecimal => KeyCode.NumpadDecimal,

            // ═══ Symbol keys
            Key.GraveAccent => KeyCode.Grave,
            Key.Minus => KeyCode.Minus,
            Key.Equal => KeyCode.Equals,
            Key.LeftBracket => KeyCode.LeftBracket,
            Key.RightBracket => KeyCode.RightBracket,
            Key.BackSlash => KeyCode.Backslash,
            Key.Semicolon => KeyCode.Semicolon,
            Key.Apostrophe => KeyCode.Apostrophe,
            Key.Comma => KeyCode.Comma,
            Key.Period => KeyCode.Period,
            Key.Slash => KeyCode.Slash,

            _ => null // ═══ Unsupported key
        };
    }
}
