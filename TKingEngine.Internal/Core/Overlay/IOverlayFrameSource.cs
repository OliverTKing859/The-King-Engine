namespace TKingEngine.Internal.Core.Overlay;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Core.Diagnostics;

/// <summary>Render-thread consumer contract for the latest immutable overlay frame.</summary>
[ModuleServiceContract("UserInterface", "Renderer")]
public interface IOverlayFrameSource
{
    OverlayFrameSnapshot? CurrentFrame { get; }
}

internal sealed record OverlayOptions(
    bool Enabled,
    bool ShowLeftWing,
    bool ShowRightWing,
    float Scale,
    IReadOnlyList<(string Label, string Value)>? GamePanelRows);

internal interface IOverlayBackend : IDisposable
{
    OverlayFrameSnapshot Render(EngineDiagnosticsSnapshot diagnostics, OverlayOptions options);
}

[ModuleServiceContract("Engine", "UserInterface")]
internal interface IOverlayBackendFactory
{
    IOverlayBackend Create();
}
