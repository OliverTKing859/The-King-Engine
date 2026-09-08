using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Shader.Stage;
using TKingEngine.Assets;
using TKingEngine.Internal.Graphics.Shader;
using TKingEngine.Modules.Graphics.Manager;

namespace TKingEngine.Modules.Shader
{
    /// <summary>
    ///     Lädt Shader logisch über das Asset-System und übergibt interne Binärdaten an Graphics.
    /// </summary>
    internal sealed class ShaderManager : IShader, IDisposable
    {
        private readonly ILogger logger;
        private readonly AssetLoader assetLoader;
        private readonly Dictionary<ShaderKey, ShaderAsset> shaderAssets = new();
        private readonly Dictionary<ShaderKey, ShaderBinary> shaderBinaries = new();

        private IGraphicsManager? graphicsManager;
        private bool isDisposed;

        public ShaderManager(ILogger logger, AssetLoader assetLoader)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(assetLoader);

            this.logger = logger;
            this.assetLoader = assetLoader;
        }

        public void Attach(IGraphicsManager graphicsManager)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(graphicsManager);

            this.graphicsManager = graphicsManager;
        }

        public ShaderAsset LoadShader(
            string name,
            ShaderStage stage,
            string entryPoint = "main")
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (graphicsManager is null)
                throw new InvalidOperationException("Graphics manager must be attached before loading shaders.");

            ShaderKey key = new(name, stage, entryPoint);

            if (shaderAssets.TryGetValue(key, out ShaderAsset cachedAsset))
                return cachedAsset;

            ShaderBinary binary = assetLoader.LoadShader(name, stage, entryPoint);
            ShaderAsset asset = new(name, stage, entryPoint);

            shaderBinaries[key] = binary;
            shaderAssets[key] = asset;

            graphicsManager.SubmitShader(binary);

            logger.Info(
                LogCategory.Render,
                nameof(ShaderManager),
                $"Loaded shader asset '{name}' ({stage})."
            );

            return asset;
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            shaderAssets.Clear();
            shaderBinaries.Clear();
            graphicsManager = null;
            isDisposed = true;
        }

        private readonly record struct ShaderKey(
            string Name,
            ShaderStage Stage,
            string EntryPoint
        );
    }
}
