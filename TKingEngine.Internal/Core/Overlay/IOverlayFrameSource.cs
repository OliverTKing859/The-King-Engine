namespace TKingEngine.Internal.Core.Overlay;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Core.Diagnostics;

/// <summary>Render-thread consumer contract for the latest immutable overlay frame.</summary>
[ModuleContractPolicy("UserInterface", "Renderer")]
public interface IOverlayFrameSource
{
    OverlayFrameSnapshot? CurrentFrame { get; }
}

public sealed record OverlayOptions(
    bool                                         Enabled,
    bool                                         ShowLeftWing,
    bool                                         ShowRightWing,
    float                                        Scale,
    IReadOnlyList<(string Label, string Value)>? GamePanelRows
    );

public interface IOverlayBackend : IDisposable
{
    OverlayFrameSnapshot Render(EngineDiagnosticsSnapshot diagnostics, OverlayOptions options);
}

[ModuleContractPolicy("Engine", "UserInterface")]
public interface IOverlayBackendFactory
{
    IOverlayBackend Create();
}
