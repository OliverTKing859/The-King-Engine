using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Dependencies;

namespace TKingEngine.Modules.Shader.Source;

internal sealed class ShaderDependencyGraph : IShaderDependencyGraph
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly Dictionary<ShaderSourceUnitId, ShaderSourceDependencyNode> _nodes = new();
    private readonly List<ShaderSourceDependencyEdge>                           _edges = new();
    private readonly List<IReadOnlyList<ShaderSourceUnitId>>                    _cycles = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public IReadOnlyCollection<ShaderSourceDependencyNode> Nodes => _nodes.Values;

    public IReadOnlyCollection<ShaderSourceDependencyEdge> Edges => _edges;

    public IReadOnlyCollection<IReadOnlyList<ShaderSourceUnitId>> Cycles => _cycles;

    // ════════════════════════════════════════════════════════════════════════════════
    // GRAPH OPERATIONS
    // ════════════════════════════════════════════════════════════════════════════════
    public void AddNode(ShaderSourceDependencyNode node)
        => _nodes[node.Unit] = node;

    public void AddEdge(ShaderSourceDependencyEdge edge)
        => _edges.Add(edge);

    public void AddCycle(IReadOnlyList<ShaderSourceUnitId> cycle)
        => _cycles.Add(cycle.ToArray());

    public IReadOnlyCollection<ShaderSourceUnitId> GetTransitiveDependencies(
        ShaderSourceUnitId root
        )
    {
        var result = new HashSet<ShaderSourceUnitId>();
        var pending = new Stack<ShaderSourceUnitId>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            ShaderSourceUnitId current = pending.Pop();
            foreach (ShaderSourceDependencyEdge edge in _edges.Where(edge => edge.Source == current))
            {
                if (edge.Target is not ShaderSourceUnitId target || !result.Add(target))
                    continue;

                pending.Push(target);
            }
        }

        return result;
    }
}
