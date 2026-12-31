using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;

using TKingEngine.Modules.Input.Action;
using TKingEngine.Modules.Input.ActionMap;
using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.Registry
{
    /// <summary>
    ///     🤝 <b>Central input registry contract</b> responsible for managing
    ///     input action maps, registered actions, input bindings, map evaluation
    ///     context, and runtime input processing.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🗺️ The registry provides the central access point for creating and
    ///         retrieving <see cref="IInputActionMap"/> instances and registering
    ///         <see cref="IInputAction"/> instances within those maps.
    ///     </para>
    ///
    ///     <para>
    ///         ⌨️ Input bindings can be assigned through keyboard, mouse, gamepad,
    ///         and analog gamepad-axis mappings.
    ///     </para>
    ///
    ///     <para>
    ///         🗺️ Map evaluation can be restricted through a whitelist, allowing
    ///         only explicitly selected action maps to participate in runtime
    ///         input processing.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 Runtime evaluation is performed through <see cref="Process"/>,
    ///         which delegates input analysis to the registered action maps.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInputActionMap"/>
    ///         <seealso cref="IInputAction"/>
    ///         <seealso cref="IInputAnalyzer"/>
    ///     </para>
    /// </remarks>
    internal interface IInputRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Creates or retrieves an input action map identified by the specified name.
        /// </summary>
        /// <param name="name">📄 <i>Unique identifier of the input action map.</i></param>
        /// <param name="priority">📊 <i>Evaluation priority assigned to the map.</i></param>
        /// <returns>
        ///     The newly created or already registered <see cref="IInputActionMap"/>.
        /// </returns>
        IInputActionMap CreateMap(
            string name,
            int    priority = 0
            );

        /// <summary>
        ///     🔍 Retrieves an input action map by its registered identifier.
        /// </summary>
        /// <param name="name">📄 <i>Identifier of the target input action map.</i></param>
        /// <returns>
        ///     The registered <see cref="IInputActionMap"/>, or <c>null</c> when no
        ///     matching map exists.
        /// </returns>
        IInputActionMap? GetMap(string name);

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTER ACTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎯 Registers an input action within the specified action map.
        /// </summary>
        /// <param name="mapName">📄 <i>Identifier of the target input action map.</i></param>
        /// <param name="actionName">📄 <i>Identifier of the input action.</i></param>
        /// <param name="actionType">🗝️ <i>Trigger behavior assigned to the input action.</i></param>
        /// <returns>
        ///     The registered <see cref="IInputAction"/> instance.
        /// </returns>
        IInputAction RegisterAction(
            string          mapName,
            string          actionName,
            InputActionType actionType
            );

        // ════════════════════════════════════════════════════════════════════════════════
        // GET ACTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Retrieves an input action from the specified action map.
        /// </summary>
        /// <param name="mapName">📄 <i>Identifier of the target input action map.</i></param>
        /// <param name="actionName">📄 <i>Identifier of the target input action.</i></param>
        /// <returns>
        ///     The matching <see cref="IInputAction"/>, or <c>null</c> when the
        ///     action or its map does not exist.
        /// </returns>
        IInputAction GetAction(
            string mapName,
            string actionName
            );

        // ════════════════════════════════════════════════════════════════════════════════
        // BINDINGS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⌨️ Adds one or more keyboard keys as bindings to an input action.
        /// </summary>
        /// <param name="mapName">📄 <i>Identifier of the target input action map.</i></param>
        /// <param name="actionName">📄 <i>Identifier of the target input action.</i></param>
        /// <param name="keys">⌨️ <i>Keyboard keys to associate with the action.</i></param>
        void AddKey(
            string           mapName,
            string           actionName,
            params KeyCode[] keys
            );

        /// <summary>
        ///     🖱️ Adds one or more mouse buttons as bindings to an input action.
        /// </summary>
        /// <param name="mapName">📄 <i>Identifier of the target input action map.</i></param>
        /// <param name="actionName">📄 <i>Identifier of the target input action.</i></param>
        /// <param name="buttons">🖱️ <i>Mouse buttons to associate with the action.</i></param>
        void AddMouse(
            string               mapName,
            string               actionName,
            params MouseButton[] buttons
            );

        /// <summary>
        ///     🎮 Adds one or more gamepad buttons as bindings to an input action.
        /// </summary>
        /// <param name="mapName">📄 <i>Identifier of the target input action map.</i></param>
        /// <param name="actionName">📄 <i>Identifier of the target input action.</i></param>
        /// <param name="buttons">🎮 <i>Gamepad buttons to associate with the action.</i></param>
        void AddGamepad(
            string                 mapName,
            string                 actionName,
            params GamepadButton[] buttons
            );

        /// <summary>
        ///     🕹️ Adds a gamepad axis as an analog binding to an input action.
        /// </summary>
        /// <param name="mapName">📄 <i>Identifier of the target input action map.</i></param>
        /// <param name="actionName">📄 <i>Identifier of the target input action.</i></param>
        /// <param name="axis">🕹️ <i>Gamepad axis to associate with the action.</i></param>
        void AddAxis(
            string      mapName,
            string      actionName,
            GamepadAxis axis
            );

        // ════════════════════════════════════════════════════════════════════════════════
        // SET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Defines the action maps permitted to participate in input evaluation.
        /// </summary>
        /// <param name="mapNames">
        ///     🗺️ <i>Collection of registered action map identifiers allowed during evaluation.</i>
        /// </param>
        void SetMapWhitelist(IReadOnlyList<string> mapNames);

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Processes the registered input maps using the supplied input analyzer.
        /// </summary>
        /// <param name="analyzer">🔍 <i>Input analyzer providing the current input state for evaluation.</i></param>
        void Process(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🩷 Clears all registered input maps and associated registry state.
        /// </summary>
        void Clear();
    }
}
