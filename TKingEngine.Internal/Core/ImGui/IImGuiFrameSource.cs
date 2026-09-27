namespace TKingEngine.Internal.Core.ImGui;

/// <summary>Render-thread consumer contract for the latest immutable ImGui frame.</summary>
public interface IImGuiFrameSource
{
    ImGuiFrameSnapshot? CurrentFrame { get; }
}
