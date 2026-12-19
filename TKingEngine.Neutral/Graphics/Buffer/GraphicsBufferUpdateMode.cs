namespace TKingEngine.Neutral.Graphics.Buffer
{
    /// <summary>
    ///     Describes the expected update pattern. This is a backend hint, not a memory or
    ///     synchronization contract.
    /// </summary>
    public enum GraphicsBufferUpdateMode
    {
        Static,
        Occasional,
        Frequent,
        PerFrame,
        GpuGenerated
    }
}
