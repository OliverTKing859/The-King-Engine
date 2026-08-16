using TKingEngine.API.Input.Action.Type;

using TKingEngine.Modules.Input.Action;
using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.ActionMap
{
    internal interface IInputActionMap
    {
        /// <summary>📄 Unique identifier name of this action map.</summary>
        string Name { get; }
        int Priority { get; }
        ulong CreationIndex { get; }

        /// <summary>
        ///     📜 Registers a new action within this map and returns a binding builder.
        /// </summary>
        /// <param name="actionName">📄 <i>Unique action name within this map.</i></param>
        /// <param name="actionType">🏷️ <i>Behavioral activation model for the action.</i></param>
        /// <returns>🤝 <i>Fluent interface for registering physical device bindings.</i></returns>
        IInputAction Register(
            string actionName,
            InputActionType actionType
        );

        IInputAction GetAction(string actionName);

        bool Evaluate(IInputAnalyzer analyzer);

        void Destroy();
    }
}
