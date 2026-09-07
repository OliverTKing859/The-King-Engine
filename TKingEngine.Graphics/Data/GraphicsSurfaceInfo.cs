namespace TKingEngine.Graphics.Data
{
    /// <summary>
    ///     Backend-neutral native target and initial extent used for surface creation.
    /// </summary>
    internal readonly record struct GraphicsSurfaceInfo(
        GraphicsNativeWindowHandle NativeHandle,
        GraphicsExtent             InitialExtent
    );
}
