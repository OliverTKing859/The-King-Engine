using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Commands
{
    /// <summary>
    /// Neutral command recorder used while backend command execution is migrated.
    /// </summary>
    internal sealed class RecordingGraphicsCommandEncoder : GraphicsCommandEncoder
    {
        private readonly List<GraphicsDrawCommand> draws = new();
        private bool isDisposed;
        private bool isFinished;

        public RecordingGraphicsCommandEncoder(GraphicsDevice device)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
        }

        public override GraphicsDevice Device { get; }

        public override GraphicsRenderEncoder BeginRender(GraphicsPresenter presenter)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(presenter);
            if (isFinished)
                throw new InvalidOperationException("The command encoder has already been finished.");
            return new RecordingGraphicsRenderEncoder(this, draws);
        }

        public override GraphicsSubmission Finish()
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            isFinished = true;
            return new RecordingGraphicsSubmission(draws.ToArray());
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
        private readonly List<GraphicsDrawCommand> draws;
        private bool isDisposed;

        public RecordingGraphicsRenderEncoder(
            GraphicsCommandEncoder commandEncoder,
            List<GraphicsDrawCommand> draws)
        {
            CommandEncoder = commandEncoder;
            this.draws = draws;
        }

        public override GraphicsCommandEncoder CommandEncoder { get; }

        public override void Draw(GraphicsDrawCommand command)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            if (command.VertexCount == 0 && command.IndexCount == 0)
                throw new ArgumentException("A draw command must contain vertices or indices.", nameof(command));
            draws.Add(command);
        }

        public override void Dispose() => isDisposed = true;
    }

    internal sealed record class RecordingGraphicsSubmission(
        IReadOnlyList<GraphicsDrawCommand> Draws) : GraphicsSubmission;
}
