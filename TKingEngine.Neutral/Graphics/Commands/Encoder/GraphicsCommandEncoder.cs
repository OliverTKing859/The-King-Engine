using TKingEngine.Neutral.Graphics.Commands.Encoder.Render;
using TKingEngine.Neutral.Graphics.Commands.Encoder.State;
using TKingEngine.Neutral.Graphics.Commands.Submission;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Presentation;

namespace TKingEngine.Neutral.Graphics.Commands.Encoder
{
    /// <summary>
    ///     Encodes backend-neutral GPU command streams for later submission and presentation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The encoder follows a strict lifecycle governed by <see cref="CommandEncoderState"/>:
    ///         <c>Ready → Recording → Ready → Finished → Disposed</c>.
    ///         Sequential render sections are supported: after one <see cref="GraphicsRenderEncoder"/>
    ///         is disposed, another may be opened before <see cref="Finish"/> is called.
    ///     </para>
    ///     <para>An empty recording — no render sections opened — may be finished legally.</para>
    /// </remarks>
    public abstract class GraphicsCommandEncoder : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsDevice Device { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // COMMAND RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Begins a new render section and returns a <see cref="GraphicsRenderEncoder"/>.
        /// </summary>
        /// <remarks>
        ///     Only one render encoder may be active at a time. Dispose the returned encoder
        ///     before calling <see cref="Finish"/> or opening another render section.
        /// </remarks>
        /// <exception cref="ObjectDisposedException">The encoder has been disposed.</exception>
        /// <exception cref="InvalidOperationException">
        ///     A render encoder is already active, or <see cref="Finish"/> has already been called.
        /// </exception>
        public abstract GraphicsRenderEncoder BeginRender(GraphicsPresenter presenter);

        /// <summary>
        ///     Finishes command encoding and returns a <see cref="GraphicsSubmission"/>.
        /// </summary>
        /// <remarks>
        ///     All active render encoders must be disposed before this is called.
        ///     <see cref="Finish"/> may only be called once.
        /// </remarks>
        /// <exception cref="ObjectDisposedException">The encoder has been disposed.</exception>
        /// <exception cref="InvalidOperationException">
        ///     A render encoder is still active, or <see cref="Finish"/> has already been called.
        /// </exception>
        public abstract GraphicsSubmission Finish(ulong frameId);

        /// <summary>Releases resources held by the encoder. Safe to call multiple times.</summary>
        public abstract void Dispose();
    }
}
