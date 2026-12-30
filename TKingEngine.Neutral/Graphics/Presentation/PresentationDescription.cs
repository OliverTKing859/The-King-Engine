using TKingEngine.Neutral.Graphics.Primitives;

namespace TKingEngine.Neutral.Graphics.Presentation
{
    /// <summary>
    ///     Describes the backend-neutral native presentation target used to connect a window to GPU presentation.
    /// </summary>
    public readonly record struct PresentationDescription(
        INativePresentationTarget NativeTarget,
        GraphicsExtent2D          InitialExtent
        );
}
