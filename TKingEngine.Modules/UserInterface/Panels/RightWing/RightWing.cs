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
        DearImGui.SetNextWindowPos(new System.Numerics.Vector2(Math.Max(10, viewportWidth - 300), 10), ImGuiCond.Always);
        DearImGui.SetNextWindowSize(new System.Numerics.Vector2(280, 0), ImGuiCond.Always);
        DearImGui.SetNextWindowBgAlpha(0.72f);
        if (DearImGui.Begin("TKE##right-wing", ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.AlwaysAutoResize))
        {
            double frameMs = snapshot.Render.ExecuteTotalMs;
            DearImGui.Text($"{"FPS",-12} {FormatFps(frameMs)}");
            DearImGui.Text($"{"Frame Time",-12} {FormatMs(frameMs)}");
            DearImGui.Text($"{"Game Update",-12} {FormatMs(snapshot.Game.UpdateDurationMs)}");
            DearImGui.Spacing();
            DearImGui.Text($"{"Resolution",-12} {snapshot.Render.Width}x{snapshot.Render.Height}");
            DearImGui.Text($"{"In-Flight",-12} {snapshot.Render.InFlightFrames}");
            DearImGui.Text($"{"Vertices",-12} {snapshot.Render.VertexCount}");
            DearImGui.Text($"{"Indices",-12} {snapshot.Render.IndexCount}");

            /* ── Render Diagnostics (commented out) ─────────────────────────────
            DearImGui.Spacing();
            DearImGui.Text("Render Diagnostics");
            DearImGui.Separator();
            DearImGui.Text($"Frame ID        {snapshot.Render.FrameId}");
            DearImGui.Text($"Frame Age       {Ms(snapshot.Render.FrameAgeMs)}");
            DearImGui.Text($"Queue Depth     {snapshot.Render.QueueDepth}");
            DearImGui.Text($"FenceWait       {Ms(snapshot.Render.FenceWaitMs)}");
            DearImGui.Text($"DescriptorReset {Ms(snapshot.Render.DescriptorResetMs)}");
            DearImGui.Text($"Acquire         {Ms(snapshot.Render.AcquireMs)}");
            DearImGui.Text($"Recording       {Ms(snapshot.Render.RecordingMs)}");
            DearImGui.Text($"QueueSubmit     {Ms(snapshot.Render.QueueSubmitMs)}");
            DearImGui.Text($"Present         {Ms(snapshot.Render.PresentMs)}");
            DearImGui.Text($"ExecuteTotal    {Ms(snapshot.Render.ExecuteTotalMs)}");
            ── End Render Diagnostics ────────────────────────────────────────── */
        }

        DearImGui.End();
    }

    private static string FormatMs(double value) => double.IsNaN(value) ? "n/a" : $"{value:F2} ms";

    private static string FormatFps(double frameMs)
        => double.IsNaN(frameMs) || frameMs <= 0 ? "n/a" : $"{1000.0 / frameMs:F1}";
}
