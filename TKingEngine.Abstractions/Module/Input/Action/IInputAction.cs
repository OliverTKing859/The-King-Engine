using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;

namespace TKingEngine.Abstractions.Module.Input.Action
{
    /// <summary>
    ///     🤝 Fluent binding builder interface for attaching physical device controls to a semantic input action.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the public contract for chaining device bindings onto an input action.
    ///         It abstracts physical inputs across keyboard, mouse, and gamepad peripherals.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputActionMap"/>
    ///     </para>
    /// </remarks>
    public interface IInputAction
    {
        /// <summary>
        ///     ⌨️ Attaches a primary keyboard key and optional modifier keys to this action.
        /// </summary>
        /// <param name="key">⌨️ <i>The primary key code.</i></param>
        /// <param name="modifiers">⌨️ <i>Optional modifier keys required for activation.</i></param>
        /// <returns>🤝 <i>Self reference for fluent method chaining.</i></returns>
        IInputAction AddKey(KeyCode key, params KeyCode[] modifiers);
        /// <summary>
        ///     🖱️ Attaches a primary mouse button and optional modifier buttons to this action.
        /// </summary>
        /// <param name="button">🖱️ <i>The primary mouse button.</i></param>
        /// <param name="modifiers">🖱️ <i>Optional modifier buttons required for activation.</i></param>
        /// <returns>🤝 <i>Self reference for fluent method chaining.</i></returns>
        IInputAction AddMouse(MouseButton button, params MouseButton[] modifiers);
        /// <summary>
        ///     🎮 Attaches a primary gamepad button and optional modifier buttons to this action.
        /// </summary>
        /// <param name="button">🎮 <i>The primary gamepad button.</i></param>
        /// <param name="modifiers">🎮 <i>Optional modifier buttons required for activation.</i></param>
        /// <returns>🤝 <i>Self reference for fluent method chaining.</i></returns>
        IInputAction AddGamepad(GamepadButton button, params GamepadButton[] modifiers);
        /// <summary>
        ///     🕹️ Attaches an analog gamepad axis control to this action.
        /// </summary>
        /// <param name="axis">🕹️ <i>The targeted analog gamepad axis.</i></param>
        /// <returns>🤝 <i>Self reference for fluent method chaining.</i></returns>
        IInputAction AddAxis(GamepadAxis axis);
    }
}
