using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Infrastructure.Graphics.ShaderCompiler
{
    /// <summary>Neutral source-to-SPIR-V compiler boundary.</summary>
    internal interface IShaderCompiler
    {
        CompiledShaderArtifact Compile(
            string      sourcePath,
            string      source,
            ShaderStage stage
        );
    }
}
