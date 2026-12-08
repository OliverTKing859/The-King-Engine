namespace TKingEngine.Infrastructure.ImGui;

/// <summary>Display options for the development-only ImGui overlay.</summary>
internal sealed class ImGuiConfig
{
    public bool Enabled { get; set; } = true;
    public bool ShowLeftWing { get; set; } = true;
    public bool ShowRightWing { get; set; } = true;
    public bool ShowPerformance { get; set; } = true;
    public bool ShowRenderDiagnostics { get; set; } = true;
    public bool ShowGameDiagnostics { get; set; } = true;
    public bool ShowPlatformDiagnostics { get; set; }
    public bool ShowVulkanDiagnostics { get; set; } = true;
    public float UiScale { get; set; } = 1.5f;
}
