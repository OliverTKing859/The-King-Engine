using TKingEngine.API.Module.Shader;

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
    }
}

