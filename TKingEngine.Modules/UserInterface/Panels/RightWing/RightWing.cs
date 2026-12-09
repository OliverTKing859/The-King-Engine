using System;
using ImGuiNET;
using TKingEngine.Infrastructure.ImGui;
using TKingEngine.Internal.Core.Diagnostics;
using DearImGui = ImGuiNET.ImGui;

namespace TKingEngine.UI.Panels.RightWing;

internal static class RightWing
{
    public static void Draw(EngineDiagnosticsSnapshot snapshot, ImGuiConfig config, float viewportWidth)
    {
        DearImGui.SetNextWindowPos(new System.Numerics.Vector2(Math.Max(10, viewportWidth - 330), 10), ImGuiCond.Always);
        DearImGui.SetNextWindowSize(new System.Numerics.Vector2(420, 700), ImGuiCond.FirstUseEver);
        DearImGui.SetNextWindowBgAlpha(0.72f);
        if (DearImGui.Begin("Render Diagnostics##right-wing", ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav))
        {
            if (config.ShowRenderDiagnostics)
            {
                DearImGui.Text("Render Diagnostics");
                DearImGui.Separator();
                Render(snapshot.Render);
            }

            if (config.ShowGameDiagnostics)
            {
                DearImGui.Spacing();
                DearImGui.Text("Game Diagnostics");
                DearImGui.Separator();
                DearImGui.Text($"Update Sequence {snapshot.Game.UpdateSequence}");
                DearImGui.Text($"Input Sequence  {snapshot.Game.InputSequence}");
                DearImGui.Text($"Input Age       {Ms(snapshot.Game.InputAgeMs)}");
                DearImGui.Text($"Game Tick       {Ms(snapshot.Game.TickIntervalMs)}");
                DearImGui.Text($"Game Wait       {Ms(snapshot.Game.WaitDurationMs)}");
            }

            if (config.ShowPlatformDiagnostics)
            {
                DearImGui.Spacing();
                DearImGui.Text("Platform Diagnostics");
                DearImGui.Separator();
                DearImGui.Text($"Render Callback {snapshot.Platform.RenderCallbackSequence}");
                DearImGui.Text($"Resize Sequence {snapshot.Platform.ResizeSequence}");
                DearImGui.Text($"Callback Time   {Ms(snapshot.Platform.RenderDurationMs)}");
            }
        }

        DearImGui.End();
    }

    private static void Render(RenderDiagnostics value)
    {
        DearImGui.Text($"Frame ID        {value.FrameId}");
        DearImGui.Text($"Frame Age       {Ms(value.FrameAgeMs)}");
        DearImGui.Text($"Queue Depth     {value.QueueDepth}");
        DearImGui.Text($"In Flight       {value.InFlightFrames}");
        DearImGui.Spacing();
        DearImGui.Text($"FenceWait       {Ms(value.FenceWaitMs)}");
        DearImGui.Text($"DescriptorReset {Ms(value.DescriptorResetMs)}");
        DearImGui.Text($"Acquire         {Ms(value.AcquireMs)}");
        DearImGui.Text($"Recording       {Ms(value.RecordingMs)}");
        DearImGui.Text($"QueueSubmit     {Ms(value.QueueSubmitMs)}");
        DearImGui.Text($"Present         {Ms(value.PresentMs)}");
        DearImGui.Text($"ExecuteTotal    {Ms(value.ExecuteTotalMs)}");
        DearImGui.Text($"Render Tick     {Ms(value.TickIntervalMs)}");
        DearImGui.Text($"Render Wait     {Ms(value.WaitDurationMs)}");
        DearImGui.Text($"Render Execute  {Ms(value.ExecutionDurationMs)}");
    }

    private static string Ms(double value) => double.IsNaN(value) ? "n/a" : $"{value:F3} ms";
}
