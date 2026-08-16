using TKingEngine.Abstractions.Module.Input.Action.Type;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Chord;

namespace TKingEngine.Modules.Input.Bindings
{
    internal interface IInputBinding
    {
        InputChord Chord { get; }

        BindingKind Kind { get; }
        InputActionType TriggerType { get; }

        bool IsHeld(IInputAnalyzer analyzer);
        bool IsPressed(IInputAnalyzer analyzer);
        bool IsReleased(IInputAnalyzer analyzer);
        bool IsLongPressed(IInputAnalyzer analyzer);
        bool IsDoublePressed(IInputAnalyzer analyzer);

        bool IsTriggered(IInputAnalyzer analyzer);

        double GetAxis(IInputAnalyzer analyzer);

        string Serialize();
    }
}
