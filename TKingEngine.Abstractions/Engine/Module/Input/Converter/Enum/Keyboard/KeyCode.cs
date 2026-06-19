namespace TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Keyboard
{
    /// <summary>
    /// Represents keyboard key identifiers.
    /// </summary>
    /// <remarks>
    /// This enum provides a platform-agnostic representation of keyboard input.
    /// It is designed to map cleanly to underlying systems (e.g. GLFW, Win32, SDL).
    ///
    /// IMPORTANT:
    /// Values should remain stable to avoid breaking input bindings.
    ///
    /// Part of the Abstraction Layer (<see cref="Abstractions"/>).
    /// </remarks>
    public enum KeyCode
    {
        // ════════════════════════════════════════════════════════════
        // LETTERS
        // ════════════════════════════════════════════════════════════
        /// <summary>Key A.</summary>
        A, B, C, D, E, F, G, H, I, J, K, L, M,
        /// <summary>Key N.</summary>
        N, O, P, Q, R, S, T, U, V, W, X, Y, Z,

        // ════════════════════════════════════════════════════════════
        // NUMBER ROW
        // ════════════════════════════════════════════════════════════
        /// <summary>Number key 0.</summary>
        Number0, Number1, Number2, Number3, Number4,
        Number5, Number6, Number7, Number8, Number9,

        // ════════════════════════════════════════════════════════════
        // FUNCTION KEYS
        // ════════════════════════════════════════════════════════════
        /// <summary>Function key F1.</summary>
        F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,

        // ════════════════════════════════════════════════════════════
        // MODIFIERS
        // ════════════════════════════════════════════════════════════
        /// <summary>Left Shift key.</summary>
        LeftShift, RightShift,

        /// <summary>Left Control key.</summary>
        LeftControl, RightControl,

        /// <summary>Left Alt key.</summary>
        LeftAlt, RightAlt,

        // ════════════════════════════════════════════════════════════
        // NAVIGATION
        // ════════════════════════════════════════════════════════════
        /// <summary>Arrow Up key.</summary>
        Up, Down, Left, Right,

        /// <summary>Home key.</summary>
        Home, End, PageUp, PageDown,

        /// <summary>Insert key.</summary>
        Insert, Delete,

        // ════════════════════════════════════════════════════════════
        // SPECIAL
        // ════════════════════════════════════════════════════════════
        /// <summary>Space bar.</summary>
        Space,

        /// <summary>Enter/Return key.</summary>
        Enter,

        /// <summary>Escape key.</summary>
        Escape,

        /// <summary>Tab key.</summary>
        Tab,

        /// <summary>Backspace key.</summary>
        Backspace,

        /// <summary>Caps Lock key.</summary>
        CapsLock,

        /// <summary>Num Lock key.</summary>
        NumLock,

        /// <summary>Scroll Lock key.</summary>
        ScrollLock,

        /// <summary>Print Screen key.</summary>
        PrintScreen,

        /// <summary>Pause/Break key.</summary>
        Pause,

        // ════════════════════════════════════════════════════════════
        // NUMPAD
        // ════════════════════════════════════════════════════════════
        /// <summary>Numpad key 0.</summary>
        Numpad0, Numpad1, Numpad2, Numpad3, Numpad4,
        Numpad5, Numpad6, Numpad7, Numpad8, Numpad9,

        /// <summary>Numpad operators.</summary>
        NumpadAdd, NumpadSubtract, NumpadMultiply, NumpadDivide,

        /// <summary>Numpad Enter key.</summary>
        NumpadEnter,

        /// <summary>Numpad decimal separator.</summary>
        NumpadDecimal,

        // ════════════════════════════════════════════════════════════
        // SYMBOLS
        // ════════════════════════════════════════════════════════════
        /// <summary>Grave accent (`) key.</summary>
        Grave,

        /// <summary>Minus (-) key.</summary>
        Minus,

        /// <summary>Equals (=) key.</summary>
        Equals,

        /// <summary>Left bracket ([) key.</summary>
        LeftBracket,

        /// <summary>Right bracket (]) key.</summary>
        RightBracket,

        /// <summary>Backslash (\) key.</summary>
        Backslash,

        /// <summary>Semicolon (;) key.</summary>
        Semicolon,

        /// <summary>Apostrophe (') key.</summary>
        Apostrophe,

        /// <summary>Comma (,) key.</summary>
        Comma,

        /// <summary>Period (.) key.</summary>
        Period,

        /// <summary>Slash (/) key.</summary>
        Slash
    }
}
