using TKingEngine.Neutral.Graphics.Commands.Draw;

namespace TKingEngine.Neutral.Graphics.Commands.Submission
{
    /// <summary>
    ///     Represents submitted graphics work produced by command encoding,
    ///     carrying the draw lists to be executed by the backend.
    /// </summary>
    public sealed record class GraphicsSubmission(
        ulong                                       FrameId,
        IReadOnlyList<GraphicsDrawCommand>          Draws,
        IReadOnlyList<GraphicsScissoredDrawCommand> ScissoredDraws
        );
}
