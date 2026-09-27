using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Commands
{
    /// <summary>
    /// Neutral command recorder used while backend command execution is migrated.
    /// </summary>
    internal sealed class RecordingGraphicsCommandEncoder : GraphicsCommandEncoder
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly List<GraphicsDrawCommand> draws = new();
        private bool isDisposed;
        private bool isFinished;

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
            ObjectDisposedException.ThrowIf(isDisposed, this);

            ArgumentNullException.ThrowIfNull(presenter);

            if (isFinished)
                throw new InvalidOperationException(
                    "The command encoder has already been finished."
            );

            return new RecordingGraphicsRenderEncoder(this, draws);
        }

        public override GraphicsSubmission Finish(ulong frameId)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            isFinished = true;

            return new RecordingGraphicsSubmission(frameId, draws.ToArray());
        }

        public override void Dispose()
        {
            if (isDisposed)
                return;

            draws.Clear();

            isDisposed = true;
        }
    }

    internal sealed class RecordingGraphicsRenderEncoder : GraphicsRenderEncoder
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly List<GraphicsDrawCommand> draws;
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsCommandEncoder CommandEncoder { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RecordingGraphicsRenderEncoder(
            GraphicsCommandEncoder    commandEncoder,
            List<GraphicsDrawCommand> draws
            )
        {
            CommandEncoder = commandEncoder;
            this.draws     = draws;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DRAW COMMAND RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Draw(GraphicsDrawCommand command)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (command.VertexCount == 0 && command.IndexCount == 0)
                throw new ArgumentException("A draw command must contain vertices or indices.", nameof(command));

            draws.Add(command);
        }

        public override void DrawOverlay(GraphicsDrawCommand command)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (command.Overlay is null)
                throw new ArgumentException("An overlay draw command requires overlay metadata.", nameof(command));

            if (command.IndexCount == 0)
                throw new ArgumentException("An overlay draw command must contain indices.", nameof(command));

            draws.Add(command);
        }

        public override void Dispose()
            => isDisposed = true;
    }

    internal sealed record class RecordingGraphicsSubmission(
        ulong FrameId,
        IReadOnlyList<GraphicsDrawCommand> Draws
        ) : GraphicsSubmission(FrameId);
}
