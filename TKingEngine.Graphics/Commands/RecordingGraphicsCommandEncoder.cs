using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Commands.Encoder.State;
using TKingEngine.Graphics.Commands.Encoder;
using TKingEngine.Graphics.Commands.Draw;
using TKingEngine.Graphics.Commands.Encoder.Render;
using TKingEngine.Graphics.Commands.Submission;

namespace TKingEngine.Graphics.Commands
{
    /// <summary>
    ///     Neutral command recorder used while backend command execution is migrated.
    /// </summary>
    /// <remarks>
    ///     Enforces a strict <see cref="CommandEncoderState"/> state machine.
    ///     Sequential render sections are supported: after one render encoder is disposed,
    ///     another may be opened before <see cref="Finish"/> is called.
    ///     An empty recording — no render sections opened — is permitted.
    /// </remarks>
    internal sealed class RecordingGraphicsCommandEncoder : GraphicsCommandEncoder
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly List<GraphicsDrawCommand>        _draws        = new();
        private readonly List<GraphicsOverlayDrawCommand> _overlayDraws = new();
        private CommandEncoderState _state = CommandEncoderState.Ready;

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
                    "A render encoder is already active. Dispose it before beginning a new render section.");

            if (_state == CommandEncoderState.Finished)
                throw new InvalidOperationException(
                    "The command encoder has already been finished.");

            _state = CommandEncoderState.Recording;
            return new RecordingGraphicsRenderEncoder(this, _draws, _overlayDraws, OnRenderEncoderEnded);
        }

        public override GraphicsSubmission Finish(ulong frameId)
        {
            ThrowIfDisposed();

            if (_state == CommandEncoderState.Recording)
                throw new InvalidOperationException(
                    "A render encoder is still active. Dispose it before finishing the command encoder.");

            if (_state == CommandEncoderState.Finished)
                throw new InvalidOperationException(
                    "The command encoder has already been finished.");

            _state = CommandEncoderState.Finished;
            return new RecordingGraphicsSubmission(frameId, _draws.ToArray(), _overlayDraws.ToArray());
        }

        public override void Dispose()
        {
            if (_state == CommandEncoderState.Disposed)
                return;

            _draws.Clear();
            _overlayDraws.Clear();
            _state = CommandEncoderState.Disposed;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL CALLBACKS
        // ════════════════════════════════════════════════════════════════════════════════
        private void OnRenderEncoderEnded()
        {
            // Transition back to Ready so sequential render sections are permitted.
            // If the encoder was disposed while a render encoder was still outstanding,
            // ignore the late callback.
            if (_state == CommandEncoderState.Recording)
                _state = CommandEncoderState.Ready;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private void ThrowIfDisposed()
            => ObjectDisposedException.ThrowIf(_state == CommandEncoderState.Disposed, this);
    }

    internal sealed class RecordingGraphicsRenderEncoder : GraphicsRenderEncoder
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly List<GraphicsDrawCommand>        _draws;
        private readonly List<GraphicsOverlayDrawCommand> _overlayDraws;
        private readonly Action                           _onDisposed;
        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsCommandEncoder CommandEncoder { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RecordingGraphicsRenderEncoder(
            GraphicsCommandEncoder            commandEncoder,
            List<GraphicsDrawCommand>         draws,
            List<GraphicsOverlayDrawCommand>  overlayDraws,
            Action                            onDisposed
            )
        {
            CommandEncoder     = commandEncoder;
            this._draws        = draws;
            this._overlayDraws = overlayDraws;
            this._onDisposed   = onDisposed;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DRAW COMMAND RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Draw(GraphicsDrawCommand command)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (command.VertexCount == 0 && command.IndexCount == 0)
                throw new ArgumentException("A draw command must contain vertices or indices.", nameof(command));

            _draws.Add(command);
        }

        public override void DrawOverlay(GraphicsOverlayDrawCommand command)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (command.Overlay.ElementCount == 0)
                throw new ArgumentException("An overlay draw command must contain indices.", nameof(command));

            _overlayDraws.Add(command);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            _onDisposed();
        }
    }

    internal sealed record class RecordingGraphicsSubmission(
        ulong FrameId,
        IReadOnlyList<GraphicsDrawCommand>        Draws,
        IReadOnlyList<GraphicsOverlayDrawCommand> OverlayDraws) : GraphicsSubmission(FrameId);
}
