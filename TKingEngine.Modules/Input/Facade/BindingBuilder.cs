using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;

namespace TKingEngine.Modules.Input.Facade
{
    /// <summary>
    ///     🧰 Internal binding builder that delegates input source registration
    ///     to the owning <see cref="InputFacade"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 The builder retains the target map and action names established
    ///         by <see cref="InputFacade.Action"/> and uses them for subsequent
    ///         binding operations.
    ///     </para>
    /// </remarks>
    internal sealed class BindingBuilder : IInputBindingBuilder
    {
        /// <summary>🧰 <i>Owning input facade used to access the input registry.</i></summary>
        private readonly InputFacade _facade;

        /// <summary>📄 <i>Name of the target input map.</i></summary>
        private readonly string _mapName;

        /// <summary>📄 <i>Name of the target input action.</i></summary>
        private readonly string _actionName;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="BindingBuilder"/> class
        ///     for a specific input map and action.
        /// </summary>
        /// <param name="facade">🧰 <i>Owning input facade used for binding delegation.</i></param>
        /// <param name="mapName">📄 <i>Name of the input map receiving the binding.</i></param>
        /// <param name="actionName">📄 <i>Name of the action receiving the binding.</i></param>
        public BindingBuilder(
            InputFacade facade,
            string      mapName,
            string      actionName
            )
        {
            ArgumentNullException.ThrowIfNull(facade);
            ArgumentException.ThrowIfNullOrWhiteSpace(mapName);
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            this._facade     = facade;
            this._mapName    = mapName;
            this._actionName = actionName;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SOURCE REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <param name="keys">⌨️ <i>Keyboard keys to associate with the action.</i></param>
        /// <returns>🧰 <i>This binding builder for continued binding configuration.</i></returns>
        public IInputBindingBuilder AddKey(params KeyCode[] keys)
        {
            _facade.RequireGameThread();
            _facade._registry.AddKey(
                _mapName,
                _actionName,
                keys
                );

            return this;
        }

        /// <inheritdoc />
        /// <param name="buttons">🖱️ <i>Mouse buttons to associate with the action.</i></param>
        /// <returns>🧰 <i>This binding builder for continued binding configuration.</i></returns>
        public IInputBindingBuilder AddMouse(params MouseButton[] buttons)
        {
            _facade.RequireGameThread();
            _facade._registry.AddMouse(
                _mapName,
                _actionName,
                buttons
                );

            return this;
        }

        /// <inheritdoc />
        /// <param name="buttons">🎮 <i>Gamepad buttons to associate with the action.</i></param>
        /// <returns>🧰 <i>This binding builder for continued binding configuration.</i></returns>
        public IInputBindingBuilder AddGamepad(params GamepadButton[] buttons)
        {
            _facade.RequireGameThread();
            _facade._registry.AddGamepad(
                _mapName,
                _actionName,
                buttons
                );

            return this;
        }

        /// <inheritdoc />
        public IInputBindingBuilder AddAxis(GamepadAxis axis)
        {
            _facade.RequireGameThread();
            _facade._registry.AddAxis(
                _mapName,
                _actionName,
                axis
                );

            return this;
        }
    }
}