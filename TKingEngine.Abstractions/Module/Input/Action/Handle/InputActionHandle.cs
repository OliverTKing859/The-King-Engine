using TKingEngine.Abstractions.Module.Input.Map;

namespace TKingEngine.Abstractions.Module.Input.Action.Handle
{
    /// <summary>
    ///     🏷️ Represents a compile-time-safe, allocation-free reference to a registered input action.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputActionHandle"/> is the preferred way to reference input actions
    ///         in gameplay code. It replaces raw string lookups with a typed, autocomplete-friendly
    ///         identifier that is validated at startup rather than at runtime.
    ///     </para>
    ///     <para>
    ///         Handles are defined once in a static class per action map and reused everywhere:
    ///     </para>
    ///     <code>
    ///         public static class GameplayHandles
    ///         {
    ///             public const string Map = "Gameplay";
    ///
    ///             public static readonly InputActionHandle Jump =
    ///                 new(Map, "Jump");
    ///         }
    ///     </code>
    ///     <para>
    ///         Usage in gameplay systems:
    ///     </para>
    ///     <code>
    ///         if (input.IsActionPressed(GameplayHandles.Jump))
    ///             player.Jump();
    ///     </code>
    ///     <para>
    ///         Handles are used as dictionary keys inside <c>TKingEngine.Modules.Input.InputManager</c>.
    ///         Equality and hashing are derived from <see cref="Map"/> and <see cref="Action"/> values.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputAction"/>
    ///         <seealso cref="IInputMaps"/>
    ///     </para>
    /// </remarks>
    public readonly record struct InputActionHandle
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Unique identifier name of the action map this handle belongs to.</summary>
        public string Map { get; }
        /// <summary>📄 Unique identifier name of the action within the map.</summary>
        public string Action { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputActionHandle"/> struct.
        /// </summary>
        /// <param name="map">📄 <i>The target action map name.</i></param>
        /// <param name="action">📄 <i>The target action name within the map.</i></param>
        public InputActionHandle(string map, string action)
        {
            Map    = map;
            Action = action;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPLAY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string ToString()
            => $"{Map}/{Action}";
    }
}
