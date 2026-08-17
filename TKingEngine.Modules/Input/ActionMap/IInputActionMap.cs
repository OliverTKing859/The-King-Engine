using TKingEngine.Modules.Input.Action;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.API.Module.Input.Action.Type;

namespace TKingEngine.Modules.Input.ActionMap
{
    internal interface IInputActionMap
    {
        string Name         { get; }
        int Priority        { get; }
        ulong CreationIndex { get; }

        IInputAction Register(string actionName, InputActionType actionType);

        IInputAction GetAction(string actionName);

        bool Evaluate(IInputAnalyzer analyzer);

        void Destroy();
    }
}