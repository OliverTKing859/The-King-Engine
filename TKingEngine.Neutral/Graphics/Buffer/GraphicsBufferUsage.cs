namespace TKingEngine.Neutral.Graphics.Buffer
{
    /// <summary>
    ///     Describes the GPU operations for which a buffer is intended to be used.
    ///     Values are combinable and do not describe memory placement or CPU access.
    /// </summary>
    [Flags]
    public enum GraphicsBufferUsage
    {
        None                = 0,
        Vertex              = 1 << 0,
        Index               = 1 << 1,
        Uniform             = 1 << 2,
        Storage             = 1 << 3,
        Indirect            = 1 << 4,
        TransferSource      = 1 << 5,
        TransferDestination = 1 << 6
    }
}
