namespace TKingEngine.UI.Config;

/// <summary>Runtime configuration for the engine UI overlay.</summary>
internal sealed class UIConfig
{
    public bool  Enabled      { get; set; } = true;
    public float Scale        { get; set; } = 1.5f;
    public bool  ShowLeftWing { get; set; } = true;
    public bool  ShowRightWing{ get; set; } = true;
}
