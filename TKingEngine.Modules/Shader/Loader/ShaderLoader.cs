using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Graphics.SourceCode.ShaderCompiler;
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
        private readonly IShaderCompiler     compiler;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderLoader(
            ILogger             logger,
            IAssetLoader        assetLoader,
            IShaderRegistry     registry,
            ShaderStageResolver stageResolver,
            IShaderCompiler     compiler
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
            this.compiler      = compiler ?? throw new ArgumentNullException(nameof(compiler));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER LOADING
        // ════════════════════════════════════════════════════════════════════════════════
        public IShader Load(string assetPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);

            string normalizedAssetPath = NormalizeAssetPath(assetPath);

            if (registry.TryGetAsset(normalizedAssetPath, out IShader shader))
                return shader;

            const string entryPoint = "main";

            ShaderStage stage = stageResolver.Resolve(normalizedAssetPath);

            CompiledShaderArtifact binary = LoadOrCompile(
                normalizedAssetPath,
                stage,
                entryPoint
            );

            ShaderData shaderAsset = new(
                normalizedAssetPath,
                stage,
                entryPoint
            );

            registry.Register(
                normalizedAssetPath,
                shaderAsset,
                binary
            );

            logger.Info(
                LogCategory.Render,
                nameof(ShaderLoader),
                $"Loaded shader asset '{normalizedAssetPath}' ({stage})."
            );

            return new ShaderFacade(shaderAsset);
        }

        /// <inheritdoc cref="IShaderLoader.Reload"/>
        public IShader Reload(string assetPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);

            string normalizedAssetPath = NormalizeAssetPath(assetPath);
            const string entryPoint    = "main";
            ShaderStage stage          = stageResolver.Resolve(normalizedAssetPath);

            // Clear path caches so the file is re-read from disk.
            assetLoader.ClearCachedPath(normalizedAssetPath);
            assetLoader.ClearCachedPath(ResolveBinaryAssetPath(normalizedAssetPath));

            // Recompile — throws on error without modifying the registry.
            CompiledShaderArtifact binary = LoadOrCompile(normalizedAssetPath, stage, entryPoint);

            ShaderData shaderAsset = new(normalizedAssetPath, stage, entryPoint);
            registry.Register(normalizedAssetPath, shaderAsset, binary);

            logger.Info(
                LogCategory.Render,
                nameof(ShaderLoader),
                $"Hot-reloaded shader '{normalizedAssetPath}' ({stage})."
            );

            return new ShaderFacade(shaderAsset);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private static string NormalizeAssetPath(string assetPath)
            => assetPath
                .Replace(Path.DirectorySeparatorChar, '/')
                .Replace(Path.AltDirectorySeparatorChar, '/')
                .TrimStart('/');

        private static string ResolveBinaryAssetPath(string assetPath)
            => assetPath.EndsWith(".spv", StringComparison.OrdinalIgnoreCase)
                ? assetPath
                : $"{assetPath}.spv";

        private CompiledShaderArtifact LoadOrCompile(
            string      normalizedAssetPath,
            ShaderStage stage,
            string      entryPoint
            )
        {
            if (normalizedAssetPath.EndsWith(".spv", StringComparison.OrdinalIgnoreCase))
            {
                return new CompiledShaderArtifact(
                    stage,
                    assetLoader.LoadBinaryAsset(normalizedAssetPath),
                    normalizedAssetPath,
                    entryPoint,
                    "SPIR-V");
            }

            string binaryAssetPath = ResolveBinaryAssetPath(normalizedAssetPath);

            string? sourceFile = assetLoader.ResolveAssetPath(normalizedAssetPath);
            string? binaryFile = assetLoader.ResolveAssetPath(binaryAssetPath);

            if (binaryFile is not null && (sourceFile is null || File.GetLastWriteTimeUtc(binaryFile) >= File.GetLastWriteTimeUtc(sourceFile)))
            {
                return new CompiledShaderArtifact(
                    stage,
                    assetLoader.LoadBinaryAsset(binaryAssetPath),
                    normalizedAssetPath,
                    entryPoint,
                    "SPIR-V"
                );
            }

            if (sourceFile is null)
                throw new FileNotFoundException($"Shader source '{normalizedAssetPath}' was not found.", normalizedAssetPath);

            string source = File.ReadAllText(sourceFile);

            return compiler.Compile(
                normalizedAssetPath,
                source,
                stage
            );
        }
    }
}
