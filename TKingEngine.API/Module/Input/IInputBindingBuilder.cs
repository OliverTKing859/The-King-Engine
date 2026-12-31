using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;

namespace TKingEngine.API.Module.Input
{
    /// <summary>
    ///     🤝 Defines a fluent binding configuration contract for associating
    ///     keyboard, mouse, gamepad, and axis inputs with an input action.
    /// </summary>
    public interface IInputBindingBuilder
    {
        /// <summary>
        ///     ⌨️ Adds one or more keyboard keys to the current input binding.
        /// </summary>
        /// <param name="keys">⌨️ <i>Keyboard keys to associate with the current action.</i></param>
        /// <returns>🧰 <i>The current binding builder for continued binding configuration.</i></returns>
        IInputBindingBuilder AddKey(params KeyCode[] keys);

        /// <summary>
        ///     🖱️ Adds one or more mouse buttons to the current input binding.
        /// </summary>
        /// <param name="buttons">🖱️ <i>Mouse buttons to associate with the current action.</i></param>
        /// <returns>🧰 <i>The current binding builder for continued binding configuration.</i></returns>
        IInputBindingBuilder AddMouse(params MouseButton[] buttons);

        /// <summary>
        ///     🎮 Adds one or more gamepad buttons to the current input binding.
        /// </summary>
        /// <param name="buttons">🎮 <i>Gamepad buttons to associate with the current action.</i></param>
        /// <returns>🧰 <i>The current binding builder for continued binding configuration.</i></returns>
        IInputBindingBuilder AddGamepad(params GamepadButton[] buttons);

        /// <summary>
        ///     🕹️ Adds a gamepad axis to the current input binding.
        /// </summary>
        /// <param name="axis">🕹️ <i>Gamepad axis to associate with the current action.</i></param>
        /// <returns>🧰 <i>The current binding builder for continued binding configuration.</i></returns>
        IInputBindingBuilder AddAxis(GamepadAxis axis);
    }
}
