using TKingEngine.API.Module.Shader;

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

        /// <summary>
        ///     Submits a compiled shader asset to the engine for use during pipeline initialization.
        ///     Must be called before the graphics backend is initialized.
        /// </summary>
        /// <param name="shader">The compiled shader asset to submit.</param>
        void SubmitShader(ShaderAsset shader);
    }
}
