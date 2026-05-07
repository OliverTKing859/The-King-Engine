using TKingEngine.Abstractions.Input.Handle;

namespace TKingEngine.Abstractions.Input
{
    /// <summary>
    /// Provides the registration API for input action maps and actions.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="IInputRegistry"/> is intentionally separate from <see cref="IInput"/>.
    /// </para>
    ///
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// <see cref="IInput"/> is for <b>querying</b> input state every frame.
    /// Pass this to all gameplay systems.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// <see cref="IInputRegistry"/> is for <b>registering</b> maps and actions.
    /// Use this only inside
    /// <see cref="TKingEngine.Abstractions.Core.Engine.Game.IGame.Initialize"/>.
    /// Do not store or pass this to gameplay systems.
    /// </description>
    /// </item>
    /// </list>
    ///
    /// <para>
    /// Example usage in game bootstrap:
    /// </para>
    ///
    /// <code>
    /// public void Initialize(IGameContext context)
    /// {
    ///     var map = context.InputRegistry.CreateMap("Gameplay", priority: 50);
    ///
    ///     map.Register("Jump", InputActionType.Pressed)
    ///        .AddKey(KeyCode.Space)
    ///        .AddGamepad(GamepadButton.A);
    /// }
    /// </code>
    ///
    /// <para>
    /// Layer: <c>TKingEngine.Abstractions</c>.
    /// Implemented by <c>TKingEngine.Modules.Input.InputManager</c>.
    /// </para>
    /// </remarks>
    public interface IInputRegistry
    {
        // ════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new input action map with the given name and priority.
        /// Returns the existing map if one with the same name already exists.
        /// </summary>
        /// <param name="name">Unique map identifier (e.g. "Gameplay", "UI").</param>
        /// <param name="priority">
        /// Evaluation order. Higher values are evaluated first.
        /// The Engine map uses priority 100 by default.
        /// </param>
        /// <returns>
        /// A fluent <see cref="IInputActionMap"/> for registering actions.
        /// </returns>
        IInputActionMap CreateMap(string name, int priority = 0);

        /// <summary>
        /// Retrieves an existing map by name.
        /// </summary>
        /// <param name="name">Map identifier.</param>
        /// <returns>The map or <c>null</c> if not found.</returns>
        IInputActionMap? GetMap(string name);

        // ════════════════════════════════════════════════════════════
        // CONTEXT REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers a context that controls a set of action maps.
        /// All listed maps are activated/deactivated together when the context
        /// is enabled or disabled via <see cref="IInput.EnableContext"/> /
        /// <see cref="IInput.DisableContext"/>.
        /// </summary>
        /// <param name="handle">Handle identifying this context.</param>
        /// <param name="mapNames">Map names this context controls.</param>
        void RegisterContext(InputContextHandle handle, params string[] mapnames);
    }
}
