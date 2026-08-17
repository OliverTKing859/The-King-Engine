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
    ///     Internal contract for managing input action maps,
    ///     actions and frame evaluation.
    /// </summary>
    internal interface IInputRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════

        IInputActionMap CreateMap(
            string name,
            int priority = 0
        );

        IInputActionMap GetMap(string name);

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTION MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════

        IInputAction RegisterAction(
            string          mapName,
            string          actionName,
            InputActionType actionType
        );

        IInputAction GetAction(
            string mapName,
            string actionName
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // BINDINGS
        // ════════════════════════════════════════════════════════════════════════════════

        void AddKey(
            string mapName,
            string actionName,
            params KeyCode[] keys
        );

        void AddMouse(
            string mapName,
            string actionName,
            params MouseButton[] buttons
        );

        void AddGamepad(
            string mapName,
            string actionName,
            params GamepadButton[] buttons
        );

        void AddAxis(
            string mapName,
            string actionName,
            GamepadAxis axis
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════

        void SetMapWhitelist(IReadOnlyList<string> mapNames);

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════

        void Process(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════

        void Clear();
    }
}