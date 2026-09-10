using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Shader.Asset;
using TKingEngine.Modules.Shader.Facade;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Stage;

namespace TKingEngine.Modules.Shader.Loader
{
    /// <summary>
    ///     Loads shader assets through the asset system and registers their backend-neutral binaries.
    /// </summary>
    internal sealed class ShaderLoader : IShaderLoader
    {
        private readonly ILogger             logger;
        private readonly IAssetLoader        assetLoader;
        private readonly IShaderRegistry     registry;
        private readonly ShaderStageResolver stageResolver;

        public ShaderLoader(
            ILogger             logger,
            IAssetLoader        assetLoader,
            IShaderRegistry      registry,
            ShaderStageResolver stageResolver
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(assetLoader);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(stageResolver);

            this.logger        = logger;
            this.assetLoader   = assetLoader;
            this.registry      = registry;
            this.stageResolver = stageResolver;
        }

        public IShader Load(string assetPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);

            string normalizedAssetPath = NormalizeAssetPath(assetPath);

            if (registry.TryGetAsset(normalizedAssetPath, out IShader shader))
                return shader;

            const string entryPoint = "main";

            ShaderStage stage = stageResolver.Resolve(normalizedAssetPath);

            string binaryAssetPath = ResolveBinaryAssetPath(normalizedAssetPath);

            byte[] spirvBytes = assetLoader.LoadBinaryAsset(binaryAssetPath);

            CompiledShaderArtifact binary = new(
                stage,
                spirvBytes,
                normalizedAssetPath,
                entryPoint,
                "SPIR-V"
            );

            ShaderData shaderAsset = new(
                normalizedAssetPath,
                stage,
                entryPoint
            );

            registry.Register(normalizedAssetPath, shaderAsset, binary);

            logger.Info(
                LogCategory.Render,
                nameof(ShaderLoader),
                $"Loaded shader asset '{normalizedAssetPath}' ({stage})."
            );

            return new ShaderFacade(shaderAsset);
        }

        private static string NormalizeAssetPath(string assetPath)
            => assetPath
                .Replace(Path.DirectorySeparatorChar, '/')
                .Replace(Path.AltDirectorySeparatorChar, '/')
                .TrimStart('/');

        private static string ResolveBinaryAssetPath(string assetPath)
            => assetPath.EndsWith(".spv", StringComparison.OrdinalIgnoreCase)
                ? assetPath
                : $"{assetPath}.spv";
    }
}
