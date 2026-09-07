namespace TKingEngine.API.Graphics
{
    /// <summary>
    ///     🎨 Represents the engine-level graphics API abstraction.
    /// </summary>
    public interface IGraphics
    {
        /// <summary>
        ///     Gets the name of the configured graphics backend.
        /// </summary>
        string BackendName { get; }

        /// <summary>
        ///     Gets whether the graphics backend has completed initialization.
        /// </summary>
        bool IsInitialized { get; }

        // Later:
        // Buffers
        // Textures
        // Shaders
        // Pipelines
        // Commands
        // ...
    }
}
