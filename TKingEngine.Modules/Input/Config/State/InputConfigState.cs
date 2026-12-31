namespace TKingEngine.Modules.Input.Config.State;

/// <summary>Input-owned desired configuration for physical device creation.</summary>
internal sealed class InputConfigState
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public bool EnableKeyboard { get; private set; } = true;
    public bool EnableMouse { get; private set; } = true;
    public bool EnableGamepad { get; private set; }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONFIGURATION UPDATE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Set(
        bool enableKeyboard,
        bool enableMouse,
        bool enableGamepad
        )
    {
        EnableKeyboard = enableKeyboard;
        EnableMouse    = enableMouse;
        EnableGamepad  = enableGamepad;
    }
}
