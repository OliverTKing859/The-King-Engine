using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.Chord;
using TKingEngine.Modules.Input.Constant;
using TKingEngine.Modules.Input.Token;

namespace TKingEngine.Modules.Input.Analyzer
{
    internal interface IInputAnalyzer
    {
        void Update(double delta, double time);

        // ════════════════════════════════════════════════════════════════════════════════
        // CHORD TRIGGERED
        // ════════════════════════════════════════════════════════════════════════════════
        bool IsChordTriggered(InputChord chord);

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN STATE API
        // ════════════════════════════════════════════════════════════════════════════════
        bool IsDown(InputToken token);

        bool IsPressed(InputToken token);

        bool IsReleased(InputToken token);

        bool IsLongPressed(InputToken token);

        bool IsDoublePressed(InputToken token);

        // ════════════════════════════════════════════════════════════════════════════════
        // MULTI KEY API (CHORD BASED)
        // ════════════════════════════════════════════════════════════════════════════════
        bool IsComboHeld(InputChord chord);

        bool IsComboPressed(InputChord chord);

        bool IsComboReleased(InputChord chord);

        bool IsComboDoublePressed(InputChord chord);

        bool IsComboLongPressed(InputChord chord);

        // ════════════════════════════════════════════════════════════════════════════════
        // GAMEPAD AXIS API
        // ════════════════════════════════════════════════════════════════════════════════
        double GetAxis(GamepadAxis gamepadAxis, double deadzone = InputConstants.DefaultDeadzone);

        Vec2F<double> GetLeftStick(double deadzone = InputConstants.DefaultDeadzone, double curve = 1.8);
        Vec2F<double> GetRightStick(double deadzone = InputConstants.DefaultDeadzone, double curve = 1.8);
    }
}
