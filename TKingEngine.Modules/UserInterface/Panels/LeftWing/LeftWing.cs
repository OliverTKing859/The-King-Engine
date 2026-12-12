using ImGuiNET;
using TKingEngine.Infrastructure.ImGui;
using DearImGui = ImGuiNET.ImGui;

namespace TKingEngine.UI.Panels.LeftWing;

internal static class LeftWing
{
    public static void Draw(IReadOnlyList<(string Label, string Value)>? gameRows, ImGuiConfig config)
    {
        DearImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10), ImGuiCond.Always);
        DearImGui.SetNextWindowSize(new System.Numerics.Vector2(280, 0), ImGuiCond.Always);
        DearImGui.SetNextWindowBgAlpha(0.72f);
        if (DearImGui.Begin("CyA##left-wing", ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (gameRows is not null && gameRows.Count > 0)
            {
                foreach ((string label, string value) in gameRows)
                    DearImGui.Text($"{label,-10} {value}");
            }
            else
            {
                DearImGui.TextDisabled("(no game data)");
            }
        }

        DearImGui.End();
    }
}
