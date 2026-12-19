using TKingEngine.API.Module.Shader;

namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Neutral runtime contract exposing the compiled artifact identities of a shader
///     program or variant to other engine modules (e.g. the renderer pipeline builder).
/// </summary>
/// <remarks>
///     The mutable runtime state stays owned by the shader module. Consumers reference
///     this neutral contract instead of a shader-module-owned concrete type, so the
///     module boundary (TKE001) is preserved without <c>InternalsVisibleTo</c>.
/// </remarks>
public interface IShaderRuntimeArtifactView
{
    /// <summary>Compiled artifact identity per shader stage for the active runtime composition.</summary>
    IReadOnlyDictionary<ShaderStageKind, string> RuntimeArtifactIds { get; }
}