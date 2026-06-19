namespace TKingEngine.Abstractions.Engine.Module.Input.Binding.Kind
{
    /// <summary>
    /// Defines the classification of an input binding inside the input system.
    /// </summary>
    /// <remarks>
    /// This enum is used to separate execution paths inside the
    /// <see cref="TKingEngine.Modules.Input"/> system.
    ///
    /// It enables optimized evaluation by splitting:
    /// <list type="bullet">
    /// <item>
    /// <description><see cref="Button"/> → Digital input (pressed / held / released)</description>
    /// </item>
    /// <item>
    /// <description><see cref="Axis"/> → Analog input (continuous float values)</description>
    /// </item>
    /// </list>
    ///
    /// This separation avoids unnecessary polymorphic checks in
    /// hot-path input processing and improves cache-friendly iteration.
    /// </remarks>
    public enum BindingKind
    {
        /// <summary>
        /// Represents a digital input binding.
        /// </summary>
        /// <remarks>
        /// Used for discrete inputs such as keyboard keys, mouse buttons,
        /// and gamepad buttons. Evaluated using boolean state transitions.
        /// </remarks>
        Button,

        /// <summary>
        /// Represents an analog input binding.
        /// </summary>
        /// <remarks>
        /// Used for continuous inputs such as gamepad sticks or triggers.
        /// Produces floating-point values in the range [-1, 1].
        /// Evaluated separately from button bindings for performance and clarity.
        /// </remarks>
        Axis
    }
}
