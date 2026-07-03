using TKingEngine.Abstractions.Core.Game;
using TKingEngine.Abstractions.Module.Input.Action;

namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     ⚙️ Registration API for input action maps and bindings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IInputRegistry"/> is intentionally separated from <see cref="IInput"/>.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///                 <see cref="IInput"/> — runtime query interface used every frame by gameplay systems.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 <see cref="IInputRegistry"/> — setup interface used only during initialization.
    ///             </description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         This separation enforces strict engine-layer isolation and prevents
    ///         runtime misuse of configuration APIs.
    ///     </para>
    ///
    ///     <para>
    ///         Example usage:
    ///     </para>
    ///
    ///     <code>
    ///     var map = context.InputRegistry.CreateMap("Gameplay", priority: 50);
    ///
    ///     map.Register("Jump", InputActionType.Pressed)
    ///        .AddKey(KeyCode.Space)
    ///        .AddGamepad(GamepadButton.A);
    ///     </code>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public interface IInputRegistry
    {
        // ════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a new input action map with the given name and priority.
        ///     Returns the existing map if one with the same name already exists.
        /// </summary>
        /// <param name="name">Unique map identifier (e.g. "Gameplay", "UI").</param>
        /// <param name="priority">
        ///     Evaluation order. Higher values are evaluated first.
        ///     The Engine map uses priority 100 by default.
        /// </param>
        /// <returns>
        ///     A fluent <see cref="IInputActionMap"/> for registering actions.
        /// </returns>
        IInputActionMap CreateMap(
            string name,
            int priority = 0
        );

        /// <summary>
        ///     Retrieves an existing map by name.
        /// </summary>
        /// <param name="name">Map identifier.</param>
        /// <returns>The map or <c>null</c> if not found.</returns>
        IInputActionMap? GetMap(
            string name
        );
    }
}
