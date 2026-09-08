using TKingEngine.API.Module.Shader;
using TKingEngine.Graphics.Backend;
using TKingEngine.Graphics.Data;

using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Coordinates graphics backend configuration, initialization, and lifetime.
    /// </summary>
    internal interface IGraphicsManager :
        IInitializable,
        IGraphicsFrameSink,
        IDisposable
    {
        string BackendName { get; }

        bool IsInitialized { get; }

        /// <summary>
        ///     Attaches the already-resolved graphics backend and records the initial surface extent.
        /// </summary>
        /// <param name="backend">🛠️ <i>Resolved concrete graphics backend instance.</i></param>
        /// <param name="initialExtent">📐 <i>Initial surface extent provided at activation time.</i></param>
        void Attach(IGraphicsBackend backend, GraphicsExtent initialExtent);

        /// <summary>
        ///     Submits a compiled shader asset. Must be called before <see cref="IInitializable.Initialize"/>.
        /// </summary>
        void SubmitShader(ShaderAsset shader);
    }
}
