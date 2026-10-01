using TKingEngine.Graphics.Primitives;

namespace TKingEngine.Graphics.Presentation
{
    /// <summary>
    ///     Describes the backend-neutral native presentation target used to connect a window to GPU presentation.
    /// </summary>
    internal readonly record struct PresentationDescription(
        GraphicsNativeWindowHandle NativeHandle,
        GraphicsExtent2D           InitialExtent
    );
}
