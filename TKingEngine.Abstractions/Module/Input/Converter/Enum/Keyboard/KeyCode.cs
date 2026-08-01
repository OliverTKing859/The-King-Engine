namespace TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard
{
    /// <summary>
    ///     ⌨️ Platform-agnostic enumeration of physical keyboard key identifiers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides a standardized representation of keyboard inputs across supported operating systems
    ///         and low-level backends (such as GLFW, Win32, or SDL).
    ///     </para>
    ///     <para>
    ///         ⚠️ <i>Constraint:</i> Enum values MUST remain stable to prevent breaking persistent input bindings and configuration maps.
    ///     </para>
    /// </remarks>
    public enum KeyCode
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // LETTERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ The letter 'A' key.</summary>
        A,
        /// <summary>⌨️ The letter 'B' key.</summary>
        B,
        /// <summary>⌨️ The letter 'C' key.</summary>
        C,
        /// <summary>⌨️ The letter 'D' key.</summary>
        D,
        /// <summary>⌨️ The letter 'E' key.</summary>
        E,
        /// <summary>⌨️ The letter 'F' key.</summary>
        F,
        /// <summary>⌨️ The letter 'G' key.</summary>
        G,
        /// <summary>⌨️ The letter 'H' key.</summary>
        H,
        /// <summary>⌨️ The letter 'I' key.</summary>
        I,
        /// <summary>⌨️ The letter 'J' key.</summary>
        J,
        /// <summary>⌨️ The letter 'K' key.</summary>
        K,
        /// <summary>⌨️ The letter 'L' key.</summary>
        L,
        /// <summary>⌨️ The letter 'M' key.</summary>
        M,

        /// <summary>⌨️ The letter 'N' key.</summary>
        N,
        /// <summary>⌨️ The letter 'O' key.</summary>
        O,
        /// <summary>⌨️ The letter 'P' key.</summary>
        P,
        /// <summary>⌨️ The letter 'Q' key.</summary>
        Q,
        /// <summary>⌨️ The letter 'R' key.</summary>
        R,
        /// <summary>⌨️ The letter 'S' key.</summary>
        S,
        /// <summary>⌨️ The letter 'T' key.</summary>
        T,
        /// <summary>⌨️ The letter 'U' key.</summary>
        U,
        /// <summary>⌨️ The letter 'V' key.</summary>
        V,
        /// <summary>⌨️ The letter 'W' key.</summary>
        W,
        /// <summary>⌨️ The letter 'X' key.</summary>
        X,
        /// <summary>⌨️ The letter 'Y' key.</summary>
        Y,
        /// <summary>⌨️ The letter 'Z' key.</summary>
        Z,

        // ════════════════════════════════════════════════════════════════════════════════
        // NUMBER ROW
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ The top-row number '0' key.</summary>
        Number0,
        /// <summary>⌨️ The top-row number '1' key.</summary>
        Number1,
        /// <summary>⌨️ The top-row number '2' key.</summary>
        Number2,
        /// <summary>⌨️ The top-row number '3' key.</summary>
        Number3,
        /// <summary>⌨️ The top-row number '4' key.</summary>
        Number4,
        /// <summary>⌨️ The top-row number '5' key.</summary>
        Number5,
        /// <summary>⌨️ The top-row number '6' key.</summary>
        Number6,
        /// <summary>⌨️ The top-row number '7' key.</summary>
        Number7,
        /// <summary>⌨️ The top-row number '8' key.</summary>
        Number8,
        /// <summary>⌨️ The top-row number '9' key.</summary>
        Number9,

        // ════════════════════════════════════════════════════════════════════════════════
        // FUNCTION KEYS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ The function key 'F1'.</summary>
        F1,
        /// <summary>⌨️ The function key 'F2'.</summary>
        F2,
        /// <summary>⌨️ The function key 'F3'.</summary>
        F3,
        /// <summary>⌨️ The function key 'F4'.</summary>
        F4,
        /// <summary>⌨️ The function key 'F5'.</summary>
        F5,
        /// <summary>⌨️ The function key 'F6'.</summary>
        F6,
        /// <summary>⌨️ The function key 'F7'.</summary>
        F7,
        /// <summary>⌨️ The function key 'F8'.</summary>
        F8,
        /// <summary>⌨️ The function key 'F9'.</summary>
        F9,
        /// <summary>⌨️ The function key 'F10'.</summary>
        F10,
        /// <summary>⌨️ The function key 'F11'.</summary>
        F11,
        /// <summary>⌨️ The function key 'F12'.</summary>
        F12,

        // ════════════════════════════════════════════════════════════════════════════════
        // MODIFIERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ The left Shift modifier key.</summary>
        LeftShift,
        /// <summary>⌨️ The right Shift modifier key.</summary>
        RightShift,

        /// <summary>⌨️ The left Control modifier key.</summary>
        LeftControl,
        /// <summary>⌨️ The right Control modifier key.</summary>
        RightControl,

        /// <summary>⌨️ The left Alt modifier key.</summary>
        LeftAlt,
        /// <summary>⌨️ The right Alt modifier key.</summary>
        RightAlt,

        // ════════════════════════════════════════════════════════════════════════════════
        // NAVIGATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⬆️ The Up arrow directional key.</summary>
        Up,
        /// <summary>⬇️ The Down arrow directional key.</summary>
        Down,
        /// <summary>⬅️ The Left arrow directional key.</summary>
        Left,
        /// <summary>➡️ The Right arrow directional key.</summary>
        Right,

        /// <summary>⌨️ The Home navigation key.</summary>
        Home,
        /// <summary>⌨️ The End navigation key.</summary>
        End,

        /// <summary>⌨️ The Page Up navigation key.</summary>
        PageUp,
        /// <summary>⌨️ The Page Down navigation key.</summary>
        PageDown,

        /// <summary>⌨️ The Insert key.</summary>
        Insert,
        /// <summary>⌨️ The Delete key.</summary>
        Delete,

        // ════════════════════════════════════════════════════════════════════════════════
        // SPECIAL
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ The Spacebar key.</summary>
        Space,

        /// <summary>⌨️ The Enter / Return key.</summary>
        Enter,

        /// <summary>⌨️ The Escape key.</summary>
        Escape,

        /// <summary>⌨️ The Tabular key.</summary>
        Tab,

        /// <summary>⌨️ The Backspace key.</summary>
        Backspace,

        /// <summary>⌨️ The Caps Lock toggle key.</summary>
        CapsLock,

        /// <summary>⌨️ The Num Lock toggle key.</summary>
        NumLock,

        /// <summary>⌨️ The Scroll Lock toggle key.</summary>
        ScrollLock,

        /// <summary>⌨️ The Print Screen key.</summary>
        PrintScreen,

        /// <summary>⌨️ The Pause / Break key.</summary>
        Pause,

        // ════════════════════════════════════════════════════════════════════════════════
        // NUMPAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ The numeric keypad '0' key.</summary>
        Numpad0,
        /// <summary>⌨️ The numeric keypad '1' key.</summary>
        Numpad1,
        /// <summary>⌨️ The numeric keypad '2' key.</summary>
        Numpad2,
        /// <summary>⌨️ The numeric keypad '3' key.</summary>
        Numpad3,
        /// <summary>⌨️ The numeric keypad '4' key.</summary>
        Numpad4,
        /// <summary>⌨️ The numeric keypad '5' key.</summary>
        Numpad5,
        /// <summary>⌨️ The numeric keypad '6' key.</summary>
        Numpad6,
        /// <summary>⌨️ The numeric keypad '7' key.</summary>
        Numpad7,
        /// <summary>⌨️ The numeric keypad '8' key.</summary>
        Numpad8,
        /// <summary>⌨️ The numeric keypad '9' key.</summary>
        Numpad9,

        /// <summary>⌨️ The numeric keypad addition key (+).</summary>
        NumpadAdd,
        /// <summary>⌨️ The numeric keypad subtraction key (-).</summary>
        NumpadSubtract,
        /// <summary>⌨️ The numeric keypad multiplication key (*).</summary>
        NumpadMultiply,
        /// <summary>⌨️ The numeric keypad division key (/).summary>
        NumpadDivide,

        /// <summary>⌨️ The numeric keypad Enter key.</summary>
        NumpadEnter,

        /// <summary>⌨️ The numeric keypad decimal separator key (.).</summary>
        NumpadDecimal,

        // ════════════════════════════════════════════════════════════════════════════════
        // SYMBOLS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ The Grave accent key (`).</summary>
        Grave,

        /// <summary>⌨️ The Minus symbol key (-).</summary>
        Minus,

        /// <summary>⌨️ The Equals symbol key (=).</summary>
        Equals,

        /// <summary>⌨️ The Left bracket key ([).</summary>
        LeftBracket,

        /// <summary>⌨️ The Right bracket key (]).</summary>
        RightBracket,

        /// <summary>⌨️ The Backslash symbol key (\).</summary>
        Backslash,

        /// <summary>⌨️ The Semicolon symbol key (;).</summary>
        Semicolon,

        /// <summary>⌨️ The Apostrophe symbol key (').</summary>
        Apostrophe,

        /// <summary>⌨️ The Comma symbol key (,).</summary>
        Comma,

        /// <summary>⌨️ The Period symbol key (.).</summary>
        Period,

        /// <summary>⌨️ The Forward slash symbol key (/).</summary>
        Slash
    }
}
