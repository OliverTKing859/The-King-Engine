using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;

namespace TKingEngine.Modules.Input.Bindings.Axis
{
    internal interface IAxisBinding
    {
        GamepadAxis Axis { get; }

        double Deadzone { get; }

        BindingKind Kind { get; }

        double GetAxis(IInputAnalyzer analyzer);

        string Serialize();
    }
}
