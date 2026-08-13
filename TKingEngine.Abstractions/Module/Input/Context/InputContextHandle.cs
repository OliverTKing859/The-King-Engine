namespace TKingEngine.Abstractions.Module.Input.Context
{
    /// <summary>
    ///     📋 Strongly-typed immutable identifier representing a registered input context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as a lightweight value-based handle for referencing input contexts
    ///         without exposing raw string identifiers throughout the input system.
    ///     </para>
    ///     <para>
    ///         Context handles are immutable and value-comparable. Two handles containing
    ///         the same identifier represent the same input context.
    ///     </para>
    ///     <para>
    ///         🧩 <i>Example usage:</i>
    ///         <code>
    ///         public static class InputContexts
    ///         {
    ///             public static readonly InputContextHandle Gameplay = new("Gameplay");
    ///             public static readonly InputContextHandle Menu     = new("Menu");
    ///         }
    ///         </code>
    ///     </para>
    /// </remarks>
    public readonly record struct InputContextHandle
    {
        /// <summary>
        ///     📄 Unique identifier of the referenced input context.
        /// </summary>
        public string Name { get; }

        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputContextHandle"/> struct.
        /// </summary>
        /// <param name="name">📄 <i>Unique identifier of the input context.</i></param>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="name"/> is null, empty, or consists only of whitespace.
        /// </exception>
        public InputContextHandle(string name)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            
            Name = name;
        }

        /// <summary>
        ///     👋 Returns a formatted string representation of the handle for diagnostic logging.
        /// </summary>
        /// <returns>A formatted context identifier.</returns>
        public override string ToString()
            => $"Context:{Name}";
    }
}
