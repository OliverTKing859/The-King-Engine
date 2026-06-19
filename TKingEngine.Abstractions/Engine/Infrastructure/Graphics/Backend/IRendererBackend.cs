using TKingEngine.Abstractions.Engine.Core.Frame;

namespace TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend
{
    /// <summary>
    /// Represents a rendering backend responsible for initializing
    /// and executing frame-based rendering operations.
    /// </summary>
    public interface IRendererBackend : IDisposable
    {
        /// <summary>
        /// Initializes the renderer backend and allocates all required graphics resources.
        /// </summary>
        void Initialize();

        /// <summary>
        /// Executes a single render frame using the supplied engine-level
        /// <paramref name="frameContext"/>.
        /// </summary>
        /// <param name="frameContext">
        /// Immutable snapshot of the current frame produced by
        /// <see cref="IFrameLifecycle.BeginFrame"/>.
        /// Contains no graphics API types.
        /// </param>
        void RenderFrame(FrameContext frameContext);
    }
}
