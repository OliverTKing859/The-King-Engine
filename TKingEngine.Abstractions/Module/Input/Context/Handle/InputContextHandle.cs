namespace TKingEngine.Abstractions.Module.Input.Context.Handle
{
    /// <summary>
    ///     📋 Strongly-typed immutable identifier value structure representing an input context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📄 Serves as an efficient handle to reference registered input modes (e.g., gameplay, UI, menus) 
    ///         without relying on raw string operations during runtime lookups.
    ///     </para>
    ///     <para>
    ///         🧩 <i>Example usage:</i>
    ///         <code>
    ///         public static class InputContexts
    ///         {
    ///             public static readonly InputContextHandle Gameplay  = new("Gameplay");
    ///             public static readonly InputContextHandle Menu      = new("Menu");
    ///         }
    ///         </code>
    ///     </para>
    /// </remarks>
    public readonly record struct InputContextHandle
    {
        /// <summary>
        ///     📄 Strongly typed immutable wrapper around an input context name.
        ///     Provides a dedicated type instead of passing context identifiers as plain strings.
        /// </summary>
        public string Name { get; }

        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputContextHandle"/> struct with the specified context name.
        /// </summary>
        /// <param name="name">📄 <i>Unique identifier for the input context.</i></param>
        public InputContextHandle(string name) => Name = name;

        /// <summary>
        ///     👋 Returns a formatted string representation of the handle for diagnostic logging.
        /// </summary>
        /// <returns>A formatted context string containing the identifier name.</returns>
        public override string ToString()
            => $"Context:{Name}";
    }
}
