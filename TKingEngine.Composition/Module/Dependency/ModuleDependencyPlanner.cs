using TKingEngine.API.Core.Game;

using TKingEngine.Core.Module;

namespace TKingEngine.Composition.Module.Dependency;

/// <summary>Produces a deterministic module order from each module's declared prerequisites.</summary>
/// <remarks>
/// <see cref="IModule.Dependencies"/> describes lifecycle-order prerequisites, not every late-bound
/// module-contract edge. Cross-module contract use is separately declared on each provider-owned contract.
/// Missing dependencies, duplicate identities, and cycles are rejected before lifecycle execution.
/// </remarks>
public sealed class ModuleDependencyPlanner
{
    private static readonly IReadOnlyDictionary<GameCapability, GameCapability[]> CapabilityDependencies =
        new Dictionary<GameCapability, GameCapability[]>
        {
            [GameCapability.Time] = [],
            [GameCapability.World] = [],
            [GameCapability.Window] = [],
            [GameCapability.Input] = [GameCapability.Window],
            [GameCapability.Cursor] = [GameCapability.Window, GameCapability.Input],
            [GameCapability.Camera] = [],
            [GameCapability.Graphics] = [GameCapability.Window],
            [GameCapability.Assets] = [GameCapability.Texture],
            [GameCapability.Mesh] = [GameCapability.Graphics],
            [GameCapability.Texture] = [GameCapability.Graphics],
            [GameCapability.Shader] = [GameCapability.Assets],
            [GameCapability.Material] = [GameCapability.Shader, GameCapability.Texture],
            [GameCapability.Renderer] =
            [
                GameCapability.Graphics,
                GameCapability.Mesh,
                GameCapability.Shader,
                GameCapability.Texture
            ]
        };

    /// <summary>Orders the supplied modules so every prerequisite precedes its consumer.</summary>
    public IReadOnlyList<IModule> Plan(IEnumerable<IModule> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        IModule[] candidates = modules.ToArray();
        var byName = new Dictionary<string, IModule>(StringComparer.Ordinal);

        foreach (IModule module in candidates)
        {
            ArgumentNullException.ThrowIfNull(module);
            if (string.IsNullOrWhiteSpace(module.Name))
                throw new InvalidOperationException(
                    "A module must declare a non-empty name."
                    );

            if (!byName.TryAdd(module.Name, module))
                throw new InvalidOperationException(
                    $"Module name '{module.Name}' is registered more than once."
                    );
        }

        var state = new Dictionary<string, VisitState>(StringComparer.Ordinal);
        var path = new List<string>();
        var ordered = new List<IModule>(candidates.Length);
        foreach (IModule module in candidates)
            Visit(module);

        return ordered.AsReadOnly();

        void Visit(IModule module)
        {
            if (state.TryGetValue(module.Name, out VisitState visitState))
            {
                if (visitState == VisitState.Complete)
                    return;

                int cycleStart = path.IndexOf(module.Name);
                string cycle = string.Join(" -> ", path.Skip(cycleStart).Append(module.Name));
                throw new InvalidOperationException(
                    $"Circular module dependency detected: {cycle}."
                    );
            }

            state[module.Name] = VisitState.Visiting;
            path.Add(module.Name);
            foreach (string dependency in module.Dependencies)
            {
                if (string.IsNullOrWhiteSpace(dependency))
                    throw new InvalidOperationException(
                        $"Module '{module.Name}' declares an empty dependency."
                        );

                if (!byName.TryGetValue(dependency, out IModule? prerequisite))
                    throw new InvalidOperationException(
                        $"Module '{module.Name}' requires unregistered module '{dependency}'."
                        );

                Visit(prerequisite);
            }

            path.RemoveAt(path.Count - 1);
            state[module.Name] = VisitState.Complete;
            ordered.Add(module);
        }
    }

    /// <summary>Resolves requested game capabilities into a deterministic prerequisite order.</summary>
    public IReadOnlyList<GameCapability> Plan(GameRequirements requirements)
    {
        ArgumentNullException.ThrowIfNull(requirements);
        var ordered = new List<GameCapability>();
        var state = new Dictionary<GameCapability, VisitState>();
        var path = new List<GameCapability>();

        foreach (GameCapability capability in requirements.Capabilities.OrderBy(static value => value))
            VisitCapability(capability);

        return ordered.AsReadOnly();

        void VisitCapability(GameCapability capability)
        {
            if (state.TryGetValue(capability, out VisitState visitState))
            {
                if (visitState == VisitState.Complete)
                    return;

                int cycleStart = path.IndexOf(capability);
                string cycle = string.Join(" -> ", path.Skip(cycleStart).Append(capability));
                throw new InvalidOperationException(
                    $"Circular capability dependency detected: {cycle}."
                    );
            }

            state[capability] = VisitState.Visiting;
            path.Add(capability);
            if (CapabilityDependencies.TryGetValue(capability, out GameCapability[]? dependencies))
                foreach (GameCapability dependency in dependencies)
                    VisitCapability(dependency);
            path.RemoveAt(path.Count - 1);
            state[capability] = VisitState.Complete;
            ordered.Add(capability);
        }
    }

    private enum VisitState
    {
        Visiting,
        Complete
    }
}
