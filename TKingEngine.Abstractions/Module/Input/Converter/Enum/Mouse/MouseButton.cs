namespace TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse
{
    /// <summary>
    ///     🖱️ Platform-agnostic enumeration of physical and extended mouse buttons.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines standard primary, secondary, and scroll buttons, alongside generic high-index extra side buttons.
    ///     </para>
    /// </remarks>
    public enum MouseButton
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // STANDARDS BUTTONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Primary (left) mouse button.</summary>
        Left,
        /// <summary>🖱️ Secondary (right) mouse button.</summary>
        Right,
        /// <summary>🖱️ Middle mouse button (wheel press).</summary>
        Middle,

        // ════════════════════════════════════════════════════════════════════════════════
        // EXTRA BUTTONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Extended mouse button 4 (typically thumb/side forward button).</summary>
        Button4,
        /// <summary>🖱️ Extended mouse button 5 (typically thumb/side back button).</summary>
        Button5,
        /// <summary>🖱️ Extended generic mouse button 6.</summary>
        Button6,
        /// <summary>🖱️ Extended generic mouse button 7.</summary>
        Button7,
        /// <summary>🖱️ Extended generic mouse button 8.</summary>
        Button8,
        /// <summary>🖱️ Extended generic mouse button 9.</summary>
        Button9,
        /// <summary>🖱️ Extended generic mouse button 10.</summary>
        Button10,
        /// <summary>🖱️ Extended generic mouse button 11.</summary>
        Button11,
        /// <summary>🖱️ Extended generic mouse button 12.</summary>
        Button12
    }
}
