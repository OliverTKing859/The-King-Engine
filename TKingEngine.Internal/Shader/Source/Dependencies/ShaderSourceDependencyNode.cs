using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Internal.Shader.Source.Dependencies;

/// <summary>A node of the shader source dependency graph.</summary>
public sealed record ShaderSourceDependencyNode(
    ShaderSourceUnitId               Unit,
    ShaderSourceAssetId              Asset,
    string                           LogicalPath,
    string                           Language,
    string?                          Provenance,
    ShaderDependencyResolutionStatus Status
    );