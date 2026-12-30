using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Internal.Shader.Source.Dependencies;

/// <summary>Dependency graph of processed shader sources.</summary>
public interface IShaderDependencyGraph
{
    IReadOnlyCollection<ShaderSourceDependencyNode> Nodes { get; }

    IReadOnlyCollection<ShaderSourceDependencyEdge> Edges { get; }

    IReadOnlyCollection<IReadOnlyList<ShaderSourceUnitId>> Cycles { get; }

    IReadOnlyCollection<ShaderSourceUnitId> GetTransitiveDependencies(
        ShaderSourceUnitId root
        );
}