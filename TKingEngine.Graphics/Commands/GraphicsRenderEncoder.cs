namespace TKingEngine.Graphics.Commands
{
    /// <summary>
    ///     Encodes GPU render commands into an active graphics command encoder.
    /// </summary>
    internal abstract class GraphicsRenderEncoder : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsCommandEncoder CommandEncoder { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // DRAW COMMAND RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Draw(GraphicsDrawCommand command);

        public abstract void Dispose();
    }
}
