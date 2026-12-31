using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Processing;
using TKingEngine.Internal.Shader.Source.References;
using TKingEngine.Internal.Shader.Source.Results;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Artifacts;
using TKingEngine.Modules.Shader.Asset;
using TKingEngine.Modules.Shader.Compilation.Service;
using TKingEngine.Modules.Shader.Facade;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Source;
using TKingEngine.Modules.Shader.Stage;

namespace TKingEngine.Modules.Shader.Loader
{
    /// <summary>
    ///     Loads shader assets through the asset system and registers their backend-neutral binaries.
    /// </summary>
    internal sealed class ShaderLoader : IShaderLoader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger                        _logger;
        private readonly IAssetLoader                   _assetLoader;
        private readonly IShaderRegistry                _registry;
        private readonly ShaderStageResolver            _stageResolver;
        private readonly IShaderCompilationService      _compilationService;
        private readonly IShaderSourceProcessingService _sourceProcessing;
        private readonly ShaderArtifactManager          _artifactManager;
        private readonly ShaderDependencyIndex?         _dependencyIndex;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderLoader(
            ILogger                        logger,
            IAssetLoader                   assetLoader,
            IShaderRegistry                registry,
            ShaderStageResolver            stageResolver,
            IShaderSourceProcessingService sourceProcessing,
            IShaderCompilationService      compilationService,
            ShaderDependencyIndex?         dependencyIndex = null
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(assetLoader);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(stageResolver);

            this._logger        = logger;
            this._assetLoader   = assetLoader;
            this._registry      = registry;
            this._stageResolver = stageResolver;

            this._compilationService = compilationService
                ?? throw new ArgumentNullException(nameof(compilationService));

            this._sourceProcessing = sourceProcessing
                ?? throw new ArgumentNullException(nameof(sourceProcessing));

            this._artifactManager = new ShaderArtifactManager(this._registry);
            this._dependencyIndex = dependencyIndex;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER LOADING
        // ════════════════════════════════════════════════════════════════════════════════
        public IShader Load(string assetPath)
            => LoadConfigured(
                assetPath,
                options:
                null
                );

        public IShader LoadConfigured(
            string                    assetPath,
            ShaderCompilationOptions? options
            )
            => LoadConfigured(
                assetPath,
                "main",
                options
                );

        public IShader LoadConfigured(
            string                    assetPath,
            string                    entryPoint,
            ShaderCompilationOptions? options
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);

            string normalizedAssetPath = AssetPathParser.NormalizeRelativePath(assetPath);

            if (options is null
                && string.Equals(
                    entryPoint,
                    "main",
                    StringComparison.Ordinal
                    )
                && _registry.TryGetAsset(normalizedAssetPath, out IShader shader))
            {
                return shader;
            }

            ShaderStage stage = _stageResolver.Resolve(normalizedAssetPath);

            CompiledShaderArtifact binary = LoadOrCompile(
                normalizedAssetPath,
                stage,
                entryPoint,
                variant: null,
                variantConfiguration: null,
                options
                );

            _registry.PublishCompiled(binary);

            ShaderData shaderAsset = new(
                normalizedAssetPath,
                stage,
                entryPoint
                );

            _registry.Register(
                normalizedAssetPath,
                shaderAsset,
                binary
                );

            _logger.Info(
                LogCategory.Render,
                nameof(ShaderLoader),
                $"Loaded shader asset '{normalizedAssetPath}' ({stage})."
                );

            return new ShaderFacade(shaderAsset);
        }

        public IShader LoadVariant(
            string                 assetPath,
            ShaderStage            stage,
            ShaderVariantId        variant,
            ShaderVariantDefineSet configuration
            )
            => LoadVariant(
                assetPath,
                stage,
                "main",
                variant,
                configuration
                );

        public IShader LoadVariant(
            string                 assetPath,
            ShaderStage            stage,
            string                 entryPoint,
            ShaderVariantId        variant,
            ShaderVariantDefineSet configuration
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);
            ArgumentNullException.ThrowIfNull(configuration);

            string normalizedAssetPath = AssetPathParser.NormalizeRelativePath(assetPath);

            CompiledShaderArtifact binary = LoadOrCompile(
                normalizedAssetPath,
                stage,
                entryPoint,
                variant,
                configuration,
                options: null
                );

            _registry.PublishCompiled(binary);

            var shaderAsset = new ShaderData(
                normalizedAssetPath,
                stage,
                entryPoint
                );

            _registry.Register(
                normalizedAssetPath,
                shaderAsset,
                binary
                );

            return new ShaderFacade(shaderAsset);
        }

        /// <inheritdoc cref="IShaderLoader.Reload"/>
        public IShader Reload(string assetPath)
            => Reload(
                assetPath,
                CancellationToken.None,
                static () => true
                );

        public IShader Reload(
            string            assetPath,
            CancellationToken cancellationToken,
            Func<bool>        isCurrent
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);
            ArgumentNullException.ThrowIfNull(isCurrent);

            cancellationToken.ThrowIfCancellationRequested();

            string normalizedAssetPath = AssetPathParser.NormalizeRelativePath(assetPath);
            const string entryPoint    = "main";
            ShaderStage stage          = _stageResolver.Resolve(normalizedAssetPath);

            // ═══ Clear path caches so the file is re-read from disk.
            _assetLoader.ClearCachedPath(normalizedAssetPath);
            _assetLoader.ClearCachedPath(ResolveBinaryAssetPath(normalizedAssetPath));

            // ═══ Recompile — throws on error without modifying the registry.
            CompiledShaderArtifact binary = LoadOrCompile(
                normalizedAssetPath,
                stage,
                entryPoint,
                variant:              null,
                variantConfiguration: null,
                options:              null
                );

            _registry.PublishCompiled(binary);

            cancellationToken.ThrowIfCancellationRequested();

            if (!isCurrent())
                throw new OperationCanceledException(
                    "The shader reload result was superseded before publication.",
                    cancellationToken
                    );

            ShaderData shaderAsset = new(
                normalizedAssetPath,
                stage,
                entryPoint
                );

            _registry.Register(
                normalizedAssetPath,
                shaderAsset,
                binary
                );

            _logger.Info(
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
            string                      normalizedAssetPath,
            ShaderStage                 stage,
            string                      entryPoint,
            ShaderVariantId?            variant,
            ShaderVariantDefineSet?     variantConfiguration,
            ShaderCompilationOptions?   options
            )
        {
            if (normalizedAssetPath.EndsWith(".spv", StringComparison.OrdinalIgnoreCase))
            {
                return new CompiledShaderArtifact(
                    stage,
                    _assetLoader.LoadBinaryAsset(normalizedAssetPath),
                    normalizedAssetPath,
                    entryPoint,
                    "SPIR-V"
                    );
            }

            string binaryAssetPath = ResolveBinaryAssetPath(normalizedAssetPath);

            string? sourceFile = _assetLoader.ResolveAssetPath(normalizedAssetPath);
            string? binaryFile = _assetLoader.ResolveAssetPath(binaryAssetPath);

            if (binaryFile is not null
                && (sourceFile is null
                || File.GetLastWriteTimeUtc(binaryFile)
                >= File.GetLastWriteTimeUtc(sourceFile)
                )
            )
            {
                return new CompiledShaderArtifact(
                    stage,
                    _assetLoader.LoadBinaryAsset(binaryAssetPath),
                    normalizedAssetPath,
                    entryPoint,
                    "SPIR-V"
                    );
            }

            if (sourceFile is null)
                throw new FileNotFoundException(
                    $"Shader source '{normalizedAssetPath}' was not found.",
                    normalizedAssetPath
                    );

            ShaderSourceProcessingResult processing = _sourceProcessing.Process(
                new ShaderSourceReference(normalizedAssetPath, ShaderSourceReferenceKind.Root)
                );

            if (!processing.Succeeded)
            {
                string diagnostics = string.Join(
                    Environment.NewLine,
                    processing.Diagnostics.Select(static diagnostic => diagnostic.Message)
                    );

                throw new InvalidOperationException(
                    $"Shader source processing failed for '{normalizedAssetPath}'.{Environment.NewLine}{diagnostics}"
                    );
            }

            _dependencyIndex?.Update(normalizedAssetPath, processing.Dependencies);

            IShaderSourceUnit sourceUnit = processing.ProcessedRootSource;
            var request = new ShaderCompilationRequest(
                new ShaderCompilationRequestId($"compile:{sourceUnit.Id}:{stage}:{entryPoint}"),
                sourceUnit,
                stage,
                entryPoint,
                new ShaderCompilationTarget("Vulkan", "SPIR-V"),
                variant,
                options,
                variantConfiguration
                );

            ShaderCompilationResult result = _compilationService.Compile(request);

            if (!result.Succeeded || result.Artifact is null)
            {
                string diagnostics = string.Join(
                    Environment.NewLine,
                    result.Diagnostics.Select(static diagnostic => diagnostic.Message)
                    );

                throw new InvalidOperationException(
                    $"Shader compilation failed for '{normalizedAssetPath}'.{Environment.NewLine}{diagnostics}"
                    );
            }

            ShaderArtifact artifact = _artifactManager.Publish(
                request,
                result,
                processing
                );

            // ═══ The current graphics bootstrap still consumes CompiledShaderArtifact.
            // ═══ Keep this adapter local while the graphics migration remains out of scope.
            return new CompiledShaderArtifact(
                artifact.Id,
                artifact.Request,
                artifact.Stage,
                artifact.Data,
                normalizedAssetPath,
                artifact.EntryPoint,
                artifact.Format.Value,
                artifact.Metadata
                );
        }
    }
}
