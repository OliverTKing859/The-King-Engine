namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Beschreibt einen API-neutralen GPU-Buffer ohne backend-spezifische Flags oder Speicherkonzepte.
    /// </summary>
    internal sealed record class GraphicsBufferDescriptor(
        ulong SizeInBytes,
        GraphicsBufferKind Kind)
    {
        public bool IsEmpty => SizeInBytes == 0;
    }
}
