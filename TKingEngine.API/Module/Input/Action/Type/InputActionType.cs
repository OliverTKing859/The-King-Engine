namespace TKingEngine.API.Module.Input.Action.Type
{
    /// <summary>
    ///     🏷️ Defines the evaluation behavior and gesture model for an input action.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Dictates how raw hardware input states are interpreted during frame evaluation
    ///         (e.g., single-frame triggers, continuous holding, double presses, or continuous analog values).
    ///     </para>
    /// </remarks>
    public enum InputActionType
    {
        /// <summary>⚙️ Evaluates to active on the single frame when pressed.</summary>
        Pressed,
        /// <summary>⚙️ Evaluates to active continuously while held down.</summary>
        Held,
        /// <summary>⚙️ Evaluates to active on the single frame when released.</summary>
        Released,
        /// <summary>⚙️ Evaluates to active after being continuously held for a duration threshold.</summary>
        LongPress,
        /// <summary>⚙️ Evaluates to active upon two rapid press triggers within a time window.</summary>
        DoublePress,
        /// <summary>🕹️ Evaluates continuous dynamic scalar values from analog controls. Retained for compatibility; digital action types also support analog bindings.</summary>
        Axis
    }
}
