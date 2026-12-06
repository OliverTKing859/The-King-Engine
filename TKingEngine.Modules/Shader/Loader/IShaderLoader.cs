using TKingEngine.API.Module.Shader;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;
using ShaderStage = TKingEngine.Internal.Shader.Stage.ShaderStage;
using ShaderVariantConfiguration = TKingEngine.Internal.Shader.Domain.ShaderVariantConfiguration;

namespace TKingEngine.Modules.Shader.Loader
{
    internal interface IShaderLoader
    {
        IShader Load(string assetPath);

        /// <summary>
        ///     Forces a reload of the shader at <paramref name="assetPath"/>, bypassing the
        ///     loader's asset cache. Recompiles the source or re-reads the SPIR-V artifact,
        ///     updates the shader registry, and returns the reloaded shader.
        ///     Throws on compilation failure; the registry is not modified in that case.
        /// </summary>
        IShader Reload(string assetPath);

        IShader Reload(
            string assetPath,
            CancellationToken cancellationToken,
            Func<bool> isCurrent)
            => Reload(assetPath);

        IShader LoadVariant(
            string assetPath,
            ShaderStage stage,
            ShaderVariantId variant,
            ShaderVariantConfiguration configuration)
            => throw new NotSupportedException("Variant shader loading is not supported by this loader.");

        IShader LoadVariant(
            string assetPath,
            ShaderStage stage,
            string entryPoint,
            ShaderVariantId variant,
            ShaderVariantConfiguration configuration)
            => LoadVariant(assetPath, stage, variant, configuration);

        IShader LoadConfigured(string assetPath, ShaderCompilationOptions? options)
            => Load(assetPath);

        IShader LoadConfigured(string assetPath, string entryPoint, ShaderCompilationOptions? options)
            => LoadConfigured(assetPath, options);
    }
}

