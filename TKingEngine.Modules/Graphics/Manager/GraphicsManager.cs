using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Shader.Stage;
using TKingEngine.Graphics.Backend;
using TKingEngine.Graphics.Data;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;

using TKingEngine.Internal.Graphics.Shader;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Owns the selected graphics backend and coordinates its lifecycle.
    /// </summary>
    internal sealed class GraphicsManager : IGraphicsManager
    {
        private readonly ILogger                 logger;

        private IGraphicsBackend? backend;
        private GraphicsExtent    currentExtent;
        private bool isDisposed;

        private ShaderBinary? pendingVert;
        private ShaderBinary? pendingFrag;

        public string BackendName => backend?.Name ?? "Unconfigured";

        public bool IsInitialized { get; private set; }

        public GraphicsManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger         = logger;
        }

        public void Attach(IGraphicsBackend backend, GraphicsExtent initialExtent)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (this.backend is not null)
                throw new InvalidOperationException("A graphics backend is already attached.");

            if (initialExtent.IsEmpty)
                throw new ArgumentException("The initial graphics surface extent cannot be empty.", nameof(initialExtent));

            this.backend = backend;
            currentExtent = initialExtent;
        }

        public void SubmitShader(ShaderAsset shader)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (IsInitialized)
                throw new InvalidOperationException("Shaders must be submitted before the graphics backend is initialized.");

            ShaderBinary binary = new ShaderBinary(shader.Stage, shader.Spirv, shader.Name, shader.EntryPoint);

            switch (shader.Stage)
            {
                case ShaderStage.Vertex:
                    pendingVert = binary;
                    break;
                case ShaderStage.Fragment:
                    pendingFrag = binary;
                    break;
                default:
                    logger.Warn(
                        LogCategory.Render,
                        nameof(GraphicsManager),
                        $"Shader stage '{shader.Stage}' is not yet supported by the pipeline. Shader '{shader.Name}' ignored."
                    );
                    break;
            }
        }

        public void Initialize()
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (IsInitialized)
                return;

            if (backend is null)
                throw new InvalidOperationException("A graphics surface must be attached before initialization.");

            if (pendingVert is null || pendingFrag is null)
                throw new InvalidOperationException(
                    "Both a vertex shader and a fragment shader must be submitted via SubmitShader before initialization.");

            backend.SubmitShaders(pendingVert, pendingFrag);
            backend.Initialize();
            IsInitialized = true;

            logger.Info(
                LogCategory.Render,
                nameof(GraphicsManager),
                $"Graphics backend initialized: '{BackendName}'"
            );
        }

        public void Render(GraphicsFrame frame)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (!IsInitialized || backend is null)
                throw new InvalidOperationException("The graphics backend is not initialized.");

            if (frame.Extent != currentExtent)
            {
                backend.Resize(frame.Extent);
                currentExtent = frame.Extent;
            }

            backend.RenderFrame(frame);
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            backend?.Dispose();
            backend = null;

            IsInitialized = false;
            isDisposed = true;

            logger.Info(
                LogCategory.Render,
                nameof(GraphicsManager),
                "Graphics manager disposed."
            );
        }
    }
}
