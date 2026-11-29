namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Describes the expected update pattern. This is a backend hint, not a memory or
    ///     synchronization contract.
    /// </summary>
    internal enum GraphicsBufferUpdateMode
    {
        Static,
        Occasional,
        Frequent,
        PerFrame,
        GpuGenerated
    }
}
