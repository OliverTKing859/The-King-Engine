using TKingEngine.Neutral.Graphics.Commands.Draw;

namespace TKingEngine.Neutral.Graphics.Commands.Encoder.Render
{
    public sealed class RecordingGraphicsRenderEncoder : GraphicsRenderEncoder
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly List<GraphicsDrawCommand>          _draws;
        private readonly List<GraphicsScissoredDrawCommand> _scissoredDraws;
        private readonly Action                             _onDisposed;
        private          bool                               _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsCommandEncoder CommandEncoder { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RecordingGraphicsRenderEncoder(
            GraphicsCommandEncoder             commandEncoder,
            List<GraphicsDrawCommand>          draws,
            List<GraphicsScissoredDrawCommand> scissoredDraws,
            Action                             onDisposed
            )
        {
            CommandEncoder       = commandEncoder;
            _draws               = draws;
            _scissoredDraws      = scissoredDraws;
            _onDisposed          = onDisposed;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DRAW COMMAND RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Draw(GraphicsDrawCommand command)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (command.VertexCount == 0 && command.IndexCount == 0)
                throw new ArgumentException(
                    "A draw command must contain vertices or indices.",
                    nameof(command)
                    );

            _draws.Add(command);
        }

        public override void DrawScissored(GraphicsScissoredDrawCommand command)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (command.Range.ElementCount == 0)
                throw new ArgumentException(
                    "A scissored draw command must contain indices.",
                    nameof(command)
                    );

            _scissoredDraws.Add(command);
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

        /// <summary>
        ///     Called by the parent encoder on its own disposal to prevent this orphaned child
        ///     from writing further commands. Subsequent <see cref="Dispose"/> calls are safe no-ops.
        /// </summary>
        internal void Invalidate()
            => _isDisposed = true;
    }
}
