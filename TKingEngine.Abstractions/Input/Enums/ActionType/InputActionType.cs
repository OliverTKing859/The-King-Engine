namespace TKingEngine.Abstractions.Input.Enums.ActionType
{
    /// <summary>
    /// Defines how an input action is interpreted.
    /// </summary>
    /// <remarks>
    /// Used by the input system to determine the evaluation logic
    /// for a given action binding.
    ///
    /// Example:
    /// - <see cref="Pressed"/> → Trigger once on down event
    /// - <see cref="Held"/> → Continuous while active
    /// - <see cref="Axis"/> → Analog input (e.g. movement)
    ///
    /// Part of the Abstraction Layer (<see cref="TKingEngine.Abstractions"/>).
    /// </remarks>
    public enum InputActionType
    {
        /// <summary>Triggered once when pressed.</summary>
        Pressed,

        /// <summary>Active while held.</summary>
        Held,

        /// <summary>Triggered once when released.</summary>
        Released,

        /// <summary>Triggered after holding for a duration.</summary>
        LongPress,

        /// <summary>Triggered on rapid double press.</summary>
        DoublePress,

        /// <summary>Represents analog input.</summary>
        Axis
    }
}
