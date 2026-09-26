using TKingEngine.Internal.Core.Frame;

namespace TKingEngine.Internal.Core.Lifecycle.Cycles;

/// <summary>Prepares Game-owned values that are copied into the next render frame snapshot.</summary>
public interface IGameFramePreparable
{
    void PrepareFrame(FrameContext frameContext);
}
