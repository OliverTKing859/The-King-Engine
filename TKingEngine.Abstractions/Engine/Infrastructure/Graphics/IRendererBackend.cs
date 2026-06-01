namespace TKingEngine.Abstractions.Engine.Infrastructure.Graphics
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
        /// Executes a single render frame using the current graphics state.
        /// </summary>
        void RenderFrame();
    }
}
