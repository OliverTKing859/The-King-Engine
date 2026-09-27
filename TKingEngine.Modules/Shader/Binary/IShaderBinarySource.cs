using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Modules.Shader.Binary
{
    /// <summary>
    ///     Exposes shader binaries required by runtime graphics initialization.
    /// </summary>
    internal interface IShaderBinarySource
    {
        CompiledShaderArtifact RequireStage(ShaderStage stage);

        CompiledShaderArtifact Require(string assetPath, ShaderStage stage);
    }
}
