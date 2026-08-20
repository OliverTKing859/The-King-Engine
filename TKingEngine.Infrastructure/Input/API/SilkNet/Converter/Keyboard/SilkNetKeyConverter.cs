using Silk.NET.Input;

using System.Collections.Frozen;
using System.Collections.Generic;

using TKingEngine.API.Module.Input.Mapping.Keyboard;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Keyboard
{
    /// <summary>
    ///     🛠️ Static conversion utility mapping <b>Silk.NET keyboard keys</b>
    ///     to engine-specific <see cref="KeyCode"/> values.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Provides the conversion boundary between the Silk.NET keyboard
    ///         representation and the engine's keyboard mapping abstraction.
    ///     </para>
    ///     <para>
    ///         📦 Maintains the supported key mappings in a frozen lookup table,
    ///         allowing subsequent conversions to use the prebuilt mapping without
    ///         modifying the underlying collection.
    ///     </para>
    /// </remarks>
    internal static class SilkNetKeyConverter
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Frozen lookup table mapping Silk.NET keys to engine key codes.</i></summary>
        private static readonly FrozenDictionary<Key, KeyCode> Map = Build();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONVERSION API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Attempts to map a Silk.NET <see cref="Key"/> to an engine <see cref="KeyCode"/>.
        /// </summary>
        /// <param name="key">⌨️ <i>The Silk.NET keyboard key to convert.</i></param>
        /// <param name="value">🎯 <i>The mapped engine key code when a mapping exists; otherwise the default value.</i></param>
        /// <returns>
        ///     <see langword="true"/> when the key has a defined engine mapping;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool TryConvert(Key key, out KeyCode value)
            => Map.TryGetValue(key, out value);

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD MAP
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Builds the frozen lookup table containing the defined keyboard mappings.
        /// </summary>
        /// <returns>
        ///     A <see cref="FrozenDictionary{TKey, TValue}"/> containing the
        ///     Silk.NET-to-engine key mappings.
        /// </returns>
        private static FrozenDictionary<Key, KeyCode> Build()
        {
            var dictionary = new Dictionary<Key, KeyCode>();

            foreach (var (key, value) in GetMappings())
                dictionary[key] = value;

            return dictionary.ToFrozenDictionary();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MAPPING SOURCE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Provides the defined mappings between Silk.NET keyboard keys
        ///     and engine <see cref="KeyCode"/> values.
        /// </summary>
        /// <returns>
        ///     An enumerable sequence containing the supported key mapping pairs.
        /// </returns>
        private static IEnumerable<(Key, KeyCode)> GetMappings()
        {
            // ═══ Letter keys A-Z
            yield return (Key.A, KeyCode.A);
            yield return (Key.B, KeyCode.B);
            yield return (Key.C, KeyCode.C);
            yield return (Key.D, KeyCode.D);
            yield return (Key.E, KeyCode.E);
            yield return (Key.F, KeyCode.F);
            yield return (Key.G, KeyCode.G);
            yield return (Key.H, KeyCode.H);
            yield return (Key.I, KeyCode.I);
            yield return (Key.J, KeyCode.J);
            yield return (Key.K, KeyCode.K);
            yield return (Key.L, KeyCode.L);
            yield return (Key.M, KeyCode.M);
            yield return (Key.N, KeyCode.N);
            yield return (Key.O, KeyCode.O);
            yield return (Key.P, KeyCode.P);
            yield return (Key.Q, KeyCode.Q);
            yield return (Key.R, KeyCode.R);
            yield return (Key.S, KeyCode.S);
            yield return (Key.T, KeyCode.T);
            yield return (Key.U, KeyCode.U);
            yield return (Key.V, KeyCode.V);
            yield return (Key.W, KeyCode.W);
            yield return (Key.X, KeyCode.X);
            yield return (Key.Y, KeyCode.Y);
            yield return (Key.Z, KeyCode.Z);

            // ═══ Number keys 0-9
            yield return (Key.Number0, KeyCode.Number0);
            yield return (Key.Number1, KeyCode.Number1);
            yield return (Key.Number2, KeyCode.Number2);
            yield return (Key.Number3, KeyCode.Number3);
            yield return (Key.Number4, KeyCode.Number4);
            yield return (Key.Number5, KeyCode.Number5);
            yield return (Key.Number6, KeyCode.Number6);
            yield return (Key.Number7, KeyCode.Number7);
            yield return (Key.Number8, KeyCode.Number8);
            yield return (Key.Number9, KeyCode.Number9);

            // ═══ Function keys F1-F12
            yield return (Key.F1,  KeyCode.F1);
            yield return (Key.F2,  KeyCode.F2);
            yield return (Key.F3,  KeyCode.F3);
            yield return (Key.F4,  KeyCode.F4);
            yield return (Key.F5,  KeyCode.F5);
            yield return (Key.F6,  KeyCode.F6);
            yield return (Key.F7,  KeyCode.F7);
            yield return (Key.F8,  KeyCode.F8);
            yield return (Key.F9,  KeyCode.F9);
            yield return (Key.F10, KeyCode.F10);
            yield return (Key.F11, KeyCode.F11);
            yield return (Key.F12, KeyCode.F12);

            // ═══ Modifier keys
            yield return (Key.ShiftLeft,    KeyCode.LeftShift);
            yield return (Key.ShiftRight,   KeyCode.RightShift);
            yield return (Key.ControlLeft,  KeyCode.LeftControl);
            yield return (Key.ControlRight, KeyCode.RightControl);
            yield return (Key.AltLeft,      KeyCode.LeftAlt);
            yield return (Key.AltRight,     KeyCode.RightAlt);

            // ═══ Navigation keys
            yield return (Key.Up,       KeyCode.Up);
            yield return (Key.Down,     KeyCode.Down);
            yield return (Key.Left,     KeyCode.Left);
            yield return (Key.Right,    KeyCode.Right);
            yield return (Key.Home,     KeyCode.Home);
            yield return (Key.End,      KeyCode.End);
            yield return (Key.PageUp,   KeyCode.PageUp);
            yield return (Key.PageDown, KeyCode.PageDown);
            yield return (Key.Insert,   KeyCode.Insert);
            yield return (Key.Delete,   KeyCode.Delete);

            // ═══ Common special keys
            yield return (Key.Space,       KeyCode.Space);
            yield return (Key.Enter,       KeyCode.Enter);
            yield return (Key.Escape,      KeyCode.Escape);
            yield return (Key.Tab,         KeyCode.Tab);
            yield return (Key.Backspace,   KeyCode.Backspace);
            yield return (Key.CapsLock,    KeyCode.CapsLock);
            yield return (Key.NumLock,     KeyCode.NumLock);
            yield return (Key.ScrollLock,  KeyCode.ScrollLock);
            yield return (Key.PrintScreen, KeyCode.PrintScreen);
            yield return (Key.Pause,       KeyCode.Pause);

            // ═══ Numpad keys
            yield return (Key.Keypad0,        KeyCode.Numpad0);
            yield return (Key.Keypad1,        KeyCode.Numpad1);
            yield return (Key.Keypad2,        KeyCode.Numpad2);
            yield return (Key.Keypad3,        KeyCode.Numpad3);
            yield return (Key.Keypad4,        KeyCode.Numpad4);
            yield return (Key.Keypad5,        KeyCode.Numpad5);
            yield return (Key.Keypad6,        KeyCode.Numpad6);
            yield return (Key.Keypad7,        KeyCode.Numpad7);
            yield return (Key.Keypad8,        KeyCode.Numpad8);
            yield return (Key.Keypad9,        KeyCode.Numpad9);
            yield return (Key.KeypadAdd,      KeyCode.NumpadAdd);
            yield return (Key.KeypadSubtract, KeyCode.NumpadSubtract);
            yield return (Key.KeypadMultiply, KeyCode.NumpadMultiply);
            yield return (Key.KeypadDivide,   KeyCode.NumpadDivide);
            yield return (Key.KeypadEnter,    KeyCode.NumpadEnter);
            yield return (Key.KeypadDecimal,  KeyCode.NumpadDecimal);

            // ═══ Symbol keys
            yield return (Key.GraveAccent,  KeyCode.Grave);
            yield return (Key.Minus,        KeyCode.Minus);
            yield return (Key.Equal,        KeyCode.Equals);
            yield return (Key.LeftBracket,  KeyCode.LeftBracket);
            yield return (Key.RightBracket, KeyCode.RightBracket);
            yield return (Key.BackSlash,    KeyCode.Backslash);
            yield return (Key.Semicolon,    KeyCode.Semicolon);
            yield return (Key.Apostrophe,   KeyCode.Apostrophe);
            yield return (Key.Comma,        KeyCode.Comma);
            yield return (Key.Period,       KeyCode.Period);
            yield return (Key.Slash,        KeyCode.Slash);
        }
    }
}
