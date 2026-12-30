using TKingEngine.API.Module.Input.Action.Type;

namespace TKingEngine.API.Module.Input
{
    /// <summary>
    ///     🤝 Defines the input action map registration contract for creating
    ///     action maps and registering actions within them.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📜 Provides the map-level registration entry point used to create
    ///         input maps and configure actions associated with those maps.
    ///     </para>
    /// </remarks>
    public interface IInputRegisterMap
    {
        /// <summary>
        ///     📜 Creates and registers an input action map with the specified name and priority.
        /// </summary>
        /// <param name="name">📄 <i>Name identifying the input action map.</i></param>
        /// <param name="priority">📦 <i>Priority assigned to the input action map.</i></param>
        void CreateMap(string name, int priority = 0);

        /// <summary>
        ///     📜 Registers an input action in the specified map and returns
        ///     a builder for configuring its input bindings.
        /// </summary>
        /// <param name="mapName">📄 <i>Name of the input action map receiving the action.</i></param>
        /// <param name="actionName">📄 <i>Name identifying the input action.</i></param>
        /// <param name="actionType">🗺️ <i>Input action type defining the action's trigger behavior.</i></param>
        /// <returns>
        ///     🧰 <i>Binding builder used to configure the registered action's input sources.</i>
        /// </returns>
        IInputBindingBuilder Action(
            string          mapName,
            string          actionName,
            InputActionType actionType
            );
    }
}
