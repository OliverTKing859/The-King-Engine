using ImGuiNET;
using TKingEngine.Infrastructure.ImGui;
using TKingEngine.Internal.Core.Diagnostics;
using DearImGui = ImGuiNET.ImGui;

namespace TKingEngine.UI.Panels.LeftWing;

internal static class LeftWing
{
    public static void Draw(EngineDiagnosticsSnapshot snapshot, ImGuiConfig config)
    {
        DearImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10), ImGuiCond.Always);
        DearImGui.SetNextWindowSize(new System.Numerics.Vector2(320, 240), ImGuiCond.FirstUseEver);
        DearImGui.SetNextWindowBgAlpha(0.72f);
        if (DearImGui.Begin("TKE##left-wing", ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav))
        {
            if (config.ShowPerformance)
            {
                DearImGui.Text("TKE");
                DearImGui.Separator();
                double frameMs = snapshot.Render.ExecuteTotalMs;
                DearImGui.Text($"FPS          {FormatFps(frameMs)}");
                DearImGui.Text($"Frame Time   {FormatMs(frameMs)}");
                DearImGui.Text($"Game Update  {FormatMs(snapshot.Game.UpdateDurationMs)}");
                DearImGui.Text($"Render       {FormatMs(frameMs)}");
                DearImGui.Spacing();
            }

            DearImGui.Text($"Resolution   {snapshot.Render.Width}x{snapshot.Render.Height}");
            DearImGui.Text($"In-Flight    {snapshot.Render.InFlightFrames}");
        }

        DearImGui.End();
    }

    private static string FormatMs(double value) => double.IsNaN(value) ? "n/a" : $"{value:F2} ms";

    private static string FormatFps(double frameMs)
        => double.IsNaN(frameMs) || frameMs <= 0 ? "n/a" : $"{1000.0 / frameMs:F1}";
}
