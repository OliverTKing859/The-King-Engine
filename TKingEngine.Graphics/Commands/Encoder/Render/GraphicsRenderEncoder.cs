using TKingEngine.Graphics.Commands.Draw;
using TKingEngine.Graphics.Commands.Encoder;

namespace TKingEngine.Graphics.Commands.Encoder.Render
{
    /// <summary>
    ///     Encodes GPU render commands into an active graphics command encoder.
    /// </summary>
    /// <remarks>
    ///     Disposing this encoder signals its parent <see cref="GraphicsCommandEncoder"/> that
    ///     the render section has ended, allowing the parent to be finished or to begin a new
    ///     render section. All recording methods throw <see cref="ObjectDisposedException"/> once
    ///     the encoder has been disposed.
    /// </remarks>
    internal abstract class GraphicsRenderEncoder : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsCommandEncoder CommandEncoder { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // DRAW COMMAND RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Records a backend-neutral indexed draw command in the active render pass.</summary>
        public abstract void Draw(GraphicsDrawCommand command);

        /// <summary>
        ///     Records a backend-neutral sub-range indexed draw command with per-command scissor clipping.
        ///     Suitable for rendering that uses a shared vertex/index buffer and requires clip regions.
        /// </summary>
        public abstract void DrawScissored(GraphicsScissoredDrawCommand command);

        /// <summary>
        ///     Ends the render section and notifies the parent command encoder.
        ///     Safe to call multiple times.
        /// </summary>
        public abstract void Dispose();
    }
}
