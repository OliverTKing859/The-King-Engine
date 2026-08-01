namespace TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad
{
    /// <summary>
    ///     🎮 Standardized digital gamepad and controller buttons.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Follows an Xbox-style layout convention. Platform-specific differences across backends are normalized
    ///         within the Infrastructure Layer.
    ///     </para>
    /// </remarks>
    public enum GamepadButton
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // ABXY BUTTONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Bottom face button (A / Cross).</summary>
        A,
        /// <summary>🎮 Right face button (B / Circle).</summary>
        B,
        /// <summary>🎮 Top face button (Y / Triangle).</summary>
        Y,
        /// <summary>🎮 Left face button (X / Square).</summary>
        X,

        // ════════════════════════════════════════════════════════════════════════════════
        // BUMBERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Left shoulder bumper button.</summary>
        LeftBumper,
        /// <summary>🎮 Right shoulder bumper button.</summary>
        RightBumper,

        // ════════════════════════════════════════════════════════════════════════════════
        // TRIGGERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Left analog trigger acting as a digital threshold button.</summary>
        LeftTrigger,
        /// <summary>🎮 Right analog trigger acting as a digital threshold button.</summary>
        RightTrigger,

        // ════════════════════════════════════════════════════════════════════════════════
        // STICKS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Left thumbstick press action.</summary>
        LeftStick,
        /// <summary>🎮 Right thumbstick press action.</summary>
        RightStick,

        // ════════════════════════════════════════════════════════════════════════════════
        // D-PAD BUTTONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⬆️ Directional pad up button.</summary>
        DPadUp,
        /// <summary>⬇️ Directional pad down button.</summary>
        DPadDown,
        /// <summary>⬅️ Directional pad left button.</summary>
        DPadLeft,
        /// <summary>➡️ Directional pad right button.</summary>
        DPadRight,

        // ════════════════════════════════════════════════════════════════════════════════
        // SYSTEM BUTTONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Primary menu or Start action button.</summary>
        Start,
        /// <summary>🎮 Secondary menu, Back, or Select action button.</summary>
        Back,
        /// <summary>🎮 System-level Guide or Home button.</summary>
        Guide
    }
}
