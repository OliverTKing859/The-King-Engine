using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Composition.Modules.Contracts.Rendering
{
    /// <summary>
    ///     Exposes shader binaries required by runtime graphics initialization.
    /// </summary>
    /// <remarks>
    ///     This is a transitional bridge for the current graphics bootstrap path.
    ///     It does not transfer shader registry ownership to Graphics and is not the
    ///     artifact or program model defined by the later Shader Rework phases.
    /// </remarks>
    [ModuleServiceContract("Shader", "Graphics", "Renderer")]
    internal interface IShaderBinarySource
    {
        CompiledShaderArtifact RequireStage(ShaderStage stage);

        CompiledShaderArtifact Require(string assetPath, ShaderStage stage);

        bool TryGetArtifact(ShaderArtifactId id, out CompiledShaderArtifact artifact);
    }
}
