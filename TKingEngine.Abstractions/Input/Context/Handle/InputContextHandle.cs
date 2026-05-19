namespace TKingEngine.Abstractions.Input.Context.Handle
{
    /// <summary>
    /// Compile-time-safe reference to a registered input context.
    /// </summary>
    /// <remarks>
    /// Define contexts once in a static class:
    /// <code>
    /// public static class InputContexts
    /// {
    ///     public static readonly InputContextHandle Gameplay  = new("Gameplay");
    ///     public static readonly InputContextHandle Inventory = new("Inventory");
    ///     public static readonly InputContextHandle Menu      = new("Menu");
    /// }
    /// </code>
    /// Layer: TKingEngine.Abstractions.
    /// </remarks>
    public readonly record struct InputContextHandle
    {
        /// <summary>The unique name of this context.</summary>
        public string Name { get; }

        public InputContextHandle(string name) => Name = name;

        public override string ToString()
            => $"Context:{Name}";
    }
}
