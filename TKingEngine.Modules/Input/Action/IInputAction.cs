using TKingEngine.API.Input.Action.Type;
using TKingEngine.API.Input.Mapping.Axis;
using TKingEngine.API.Input.Mapping.Gamepad;
using TKingEngine.API.Input.Mapping.Keyboard;
using TKingEngine.API.Input.Mapping.Mouse;

using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.Action
{
    internal interface IInputAction
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        string Name { get; }
        InputActionType Type { get; }
        bool Consumed { get; }

        bool IsHeld { get; }
        bool JustPressed { get; }
        bool JustReleased { get; }
        bool IsDoublePressed { get; }
        bool IsLongPressed { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC BINDING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⌨️ Attaches a primary keyboard key and optional modifier keys to this action.
        /// </summary>
        /// <param name="key">⌨️ <i>The primary key code.</i></param>
        /// <param name="modifiers">⌨️ <i>Optional modifier keys required for activation.</i></param>
        /// <returns>🤝 <i>Self reference for fluent method chaining.</i></returns>
        IInputAction AddKey(params KeyCode[] keys);
        /// <summary>
        ///     🖱️ Attaches a primary mouse button and optional modifier buttons to this action.
        /// </summary>
        /// <param name="button">🖱️ <i>The primary mouse button.</i></param>
        /// <param name="modifiers">🖱️ <i>Optional modifier buttons required for activation.</i></param>
        /// <returns>🤝 <i>Self reference for fluent method chaining.</i></returns>
        IInputAction AddMouse(params MouseButton[] buttons);
        /// <summary>
        ///     🎮 Attaches a primary gamepad button and optional modifier buttons to this action.
        /// </summary>
        /// <param name="button">🎮 <i>The primary gamepad button.</i></param>
        /// <param name="modifiers">🎮 <i>Optional modifier buttons required for activation.</i></param>
        /// <returns>🤝 <i>Self reference for fluent method chaining.</i></returns>
        IInputAction AddGamepad(params GamepadButton[] buttons);
        /// <summary>
        ///     🕹️ Attaches an analog gamepad axis control to this action.
        /// </summary>
        /// <param name="axis">🕹️ <i>The targeted analog gamepad axis.</i></param>
        /// <returns>🤝 <i>Self reference for fluent method chaining.</i></returns>
        IInputAction AddAxis(GamepadAxis axis);

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSUMPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Marks this input action as consumed for the remainder of the evaluation frame.</summary>
        void Consume();

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════════════════════════
        void Reset();

        // ════════════════════════════════════════════════════════════════════════════════
        // EVALUATION
        // ════════════════════════════════════════════════════════════════════════════════
        void Evaluate(IInputAnalyzer analyzer);
    }
}
