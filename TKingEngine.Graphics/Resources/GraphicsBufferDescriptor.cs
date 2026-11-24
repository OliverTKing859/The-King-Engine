namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Describes a backend-neutral GPU buffer without backend-specific flags or memory concepts.
    /// </summary>
    internal sealed record class GraphicsBufferDescriptor(
        ulong              SizeInBytes,
        GraphicsBufferKind Kind
        )
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool IsZeroSized => SizeInBytes == 0;
    }
}
