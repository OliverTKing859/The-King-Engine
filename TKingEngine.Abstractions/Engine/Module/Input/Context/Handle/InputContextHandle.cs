namespace TKingEngine.Abstractions.Engine.Module.Input.Context.Handle
{
    /// <summary>
    ///     Strongly-typed identifier for an input context.
    /// </summary>
    /// <remarks>
    ///     Input context handles are used to reference registered input modes
    ///     (e.g. gameplay, UI, inventory) without relying on raw string values.
    ///     
    ///     They are typically defined once in a centralized static context registry
    ///     and reused throughout the engine.
    /// <code>
    /// public static class InputContexts
    /// {
    ///     public static readonly InputContextHandle Gameplay  = new("Gameplay");
    ///     public static readonly InputContextHandle Inventory = new("Inventory");
    ///     public static readonly InputContextHandle Menu      = new("Menu");
    /// }
    /// </code>
    /// </remarks>
    public readonly record struct InputContextHandle
    {
        /// <summary>
        ///     The unique name of the input context.
        /// </summary>
        public string Name { get; }

        /// <summary>
        ///     Initializes a new input context handle with the specified name.
        /// </summary>
        public InputContextHandle(string name) => Name = name;

        /// <summary>
        ///     Returns a debug-friendly string representation of the handle.
        /// </summary>
        public override string ToString()
            => $"Context:{Name}";
    }
}
