using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.References;

namespace TKingEngine.Internal.Shader.Source.Dependencies;

/// <summary>A directed edge of the shader source dependency graph.</summary>
public sealed record ShaderSourceDependencyEdge(
    ShaderSourceUnitId               Source,
    ShaderSourceUnitId?              Target,
    ShaderSourceReference            Reference,
    int?                             Line,
    int?                             Column,
    ShaderDependencyResolutionStatus Status
    );