namespace TKingEngine.Graphics.Data
{
    /// <summary>
    ///     Backend-neutral snapshot of the data needed to execute one graphics frame.
    /// </summary>
    internal readonly record struct GraphicsFrame(
        ulong          FrameId,
        double         DeltaTime,
        double         Alpha,
        GraphicsExtent Extent
    );
}
