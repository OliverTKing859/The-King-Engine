using TKingEngine.Internal.Shader.Source.Dependencies;

namespace TKingEngine.Modules.Shader.Source;

/// <summary>
/// Persistent, atomically replaceable reverse index of processed shader dependencies.
/// </summary>
internal sealed class ShaderDependencyIndex
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly object                              _sync = new();
    private          Dictionary<string, RootSnapshot>    _roots = new(StringComparer.OrdinalIgnoreCase);
    private          Dictionary<string, HashSet<string>> _reverse = new(StringComparer.OrdinalIgnoreCase);

    // ════════════════════════════════════════════════════════════════════════════════
    // DEPENDENCY INDEX
    // ════════════════════════════════════════════════════════════════════════════════
    public void Update(string rootLogicalPath, IShaderDependencyGraph graph)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootLogicalPath);
        ArgumentNullException.ThrowIfNull(graph);

        var snapshot = new RootSnapshot(
            rootLogicalPath,
            graph.Nodes.Select(static node => Normalize(node.LogicalPath)).ToHashSet(StringComparer.OrdinalIgnoreCase)
            );

        lock (_sync)
        {
            var roots = new Dictionary<string, RootSnapshot>(_roots, StringComparer.OrdinalIgnoreCase);
            var reverse = Clone(_reverse);
            if (roots.TryGetValue(rootLogicalPath, out RootSnapshot? previous))
            {
                foreach (string dependency in previous.Dependencies)
                    RemoveReverse(
                        reverse,
                        dependency,
                        rootLogicalPath
                        );
            }

            roots[rootLogicalPath] = snapshot;
            foreach (string dependency in snapshot.Dependencies)
            {
                if (!reverse.TryGetValue(dependency, out HashSet<string>? dependents))
                {
                    dependents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    reverse.Add(dependency, dependents);
                }
                dependents.Add(rootLogicalPath);
            }

            _roots = roots;
            _reverse = reverse;
        }
    }

    public IReadOnlyList<string> FindAffectedRoots(string logicalPath)
    {
        string key = Normalize(logicalPath);
        lock (_sync)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (_reverse.TryGetValue(key, out HashSet<string>? roots))
                result.UnionWith(roots);
            if (_roots.ContainsKey(key))
                result.Add(key);

            return result.OrderBy(static value => value, StringComparer.OrdinalIgnoreCase).ToArray();
        }
    }

    public void Remove(string rootLogicalPath)
    {
        lock (_sync)
        {
            if (!_roots.TryGetValue(rootLogicalPath, out RootSnapshot? snapshot))
                return;

            var roots = new Dictionary<string, RootSnapshot>(_roots, StringComparer.OrdinalIgnoreCase);
            var reverse = Clone(_reverse);
            roots.Remove(rootLogicalPath);
            foreach (string dependency in snapshot.Dependencies)
                RemoveReverse(
                    reverse,
                    dependency,
                    rootLogicalPath
                    );
            _roots = roots;
            _reverse = reverse;
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static Dictionary<string, HashSet<string>> Clone(
        IReadOnlyDictionary<string, HashSet<string>> source
        )
        => source.ToDictionary(
            static pair => pair.Key,
            static pair => new HashSet<string>(pair.Value, StringComparer.OrdinalIgnoreCase),
            StringComparer.OrdinalIgnoreCase
            );

    private static void RemoveReverse(
        IDictionary<string, HashSet<string>> reverse,
        string                               dependency,
        string                               root
        )
    {
        if (!reverse.TryGetValue(dependency, out HashSet<string>? roots))
            return;

        roots.Remove(root);
        if (roots.Count == 0)
            reverse.Remove(dependency);
    }

    private static string Normalize(string path)
        => path.Replace('\\', '/').TrimStart('/');

    private sealed record RootSnapshot(string Root, IReadOnlySet<string> Dependencies);
}
