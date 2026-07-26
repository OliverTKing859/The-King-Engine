using TKingEngine.Abstractions.Core.Frame;

namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     Represents a rendering backend responsible for initializing
    ///     and executing frame-based rendering operations.
    /// </summary>
    public interface IRendererBackend :
        IDisposable
    {
        /// <summary>
        ///     Initializes the renderer backend and allocates all required GPU resources.
        ///     Called once during the engine startup sequence.
        /// </summary>
        void Initialize();

        /// <summary>
        ///     Executes a single render frame using the supplied engine-level
        ///     <paramref name="frameContext"/>.
        /// </summary>
        /// <param name="frameContext">
        ///     Immutable snapshot of the current frame produced by
        ///     <see cref="IEngineFrameCycle.BeginFrame"/>.
        ///     Contains no graphics API types.
        /// </param>
        void RenderFrame(FrameContext frameContext);

        /// <summary>
        ///     Signals that the presentation surface has changed size.
        ///     Actual swapchain recreation is deferred to the next safe frame boundary.
        /// </summary>
        void Resize();

        /// <summary>
        ///     Performs an orderly GPU shutdown (device idle wait + resource cleanup).
        ///     Called before <see cref="IDisposable.Dispose"/> when an explicit shutdown
        ///     sequence is required.
        /// </summary>
        void Shutdown();
    }
}
