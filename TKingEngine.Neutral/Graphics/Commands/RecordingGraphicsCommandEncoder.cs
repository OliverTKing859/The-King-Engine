using TKingEngine.Neutral.Graphics.Commands.Draw;
using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Commands.Encoder.Render;
using TKingEngine.Neutral.Graphics.Commands.Encoder.State;
using TKingEngine.Neutral.Graphics.Commands.Submission;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Presentation;

namespace TKingEngine.Neutral.Graphics.Commands
{
    /// <summary>
    ///     Neutral command recorder that accumulates draw commands for deferred backend execution.
    /// </summary>
    /// <remarks>
    ///     Enforces a strict <see cref="CommandEncoderState"/> state machine.
    ///     Sequential render sections are supported: after one render encoder is disposed,
    ///     another may be opened before <see cref="Finish"/> is called.
    ///     An empty recording — no render sections opened — is permitted.
    /// </remarks>
    public sealed class RecordingGraphicsCommandEncoder : GraphicsCommandEncoder
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly List<GraphicsDrawCommand>          _draws          = new();
        private readonly List<GraphicsScissoredDrawCommand> _scissoredDraws = new();
        private          RecordingGraphicsRenderEncoder?    _activeRenderEncoder;
        private          CommandEncoderState                _state = CommandEncoderState.Ready;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsDevice Device { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RecordingGraphicsCommandEncoder(GraphicsDevice device)
            => Device = device ?? throw new ArgumentNullException(nameof(device));

        // ════════════════════════════════════════════════════════════════════════════════
        // COMMAND RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsRenderEncoder BeginRender(GraphicsPresenter presenter)
        {
            ThrowIfDisposed();

            ArgumentNullException.ThrowIfNull(presenter);

            if (_state == CommandEncoderState.Recording)
                throw new InvalidOperationException(
                    "A render encoder is already active. Dispose it before beginning a new render section."
                    );

            if (_state == CommandEncoderState.Finished)
                throw new InvalidOperationException(
                    "The command encoder has already been finished."
                    );

            _state = CommandEncoderState.Recording;

            _activeRenderEncoder = new RecordingGraphicsRenderEncoder(
                this,
                _draws,
                _scissoredDraws,
                OnRenderEncoderEnded
                );

            return _activeRenderEncoder;
        }

        public override GraphicsSubmission Finish(ulong frameId)
        {
            ThrowIfDisposed();

            if (_state == CommandEncoderState.Recording)
                throw new InvalidOperationException(
                    "A render encoder is still active. Dispose it before finishing the command encoder."
                    );

            if (_state == CommandEncoderState.Finished)
                throw new InvalidOperationException(
                    "The command encoder has already been finished."
                    );

            var draws          = _draws.ToArray();
            var scissoredDraws = _scissoredDraws.ToArray();

            _state = CommandEncoderState.Finished;

            return new GraphicsSubmission(
                frameId,
                draws,
                scissoredDraws
                );
        }

        public override void Dispose()
        {
            if (_state == CommandEncoderState.Disposed)
                return;

            _activeRenderEncoder?.Invalidate();
            _activeRenderEncoder = null;

            _draws.Clear();
            _scissoredDraws.Clear();

            _state = CommandEncoderState.Disposed;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL CALLBACKS
        // ════════════════════════════════════════════════════════════════════════════════
        private void OnRenderEncoderEnded()
        {
            // ═══ Transition back to Ready so sequential render sections are permitted.
            // ═══ If the encoder was disposed while a render encoder was still outstanding,
            // ═══ the child has already been invalidated — ignore the late callback.
            if (_state == CommandEncoderState.Recording)
            {
                _activeRenderEncoder = null;
                _state = CommandEncoderState.Ready;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private void ThrowIfDisposed()
            => ObjectDisposedException.ThrowIf(_state == CommandEncoderState.Disposed, this);
    }
}
