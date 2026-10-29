namespace TKingEngine.Internal.Core.Overlay;

/// <summary>Render-thread consumer contract for the latest immutable overlay frame.</summary>
public interface IOverlayFrameSource
{
    OverlayFrameSnapshot? CurrentFrame { get; }
}
