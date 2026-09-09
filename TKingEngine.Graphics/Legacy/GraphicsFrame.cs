using TKingEngine.Graphics.Primitives;

namespace TKingEngine.Graphics.Legacy
{
    /// <summary>
    ///     Legacy frame snapshot retained only for the current runtime render path.
    ///     This is an adapter payload, not a new general-purpose frame data contract.
    /// </summary>
    internal readonly record struct GraphicsFrame(
        ulong            FrameId,
        double           DeltaTime,
        double           Alpha,
        GraphicsExtent2D Extent
    );
}
