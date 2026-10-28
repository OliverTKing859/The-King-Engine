namespace TKingEngine.Graphics.Commands.Submission
{
    /// <summary>
    ///     Represents backend-neutral submitted graphics work produced by command encoding.
    /// </summary>
    internal abstract record class GraphicsSubmission(ulong FrameId);
}
