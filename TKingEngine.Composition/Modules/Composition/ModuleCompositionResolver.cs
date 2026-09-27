using TKingEngine.API.Core.Game;

namespace TKingEngine.Composition.Modules.Composition
{
    /// <summary>
    /// Resolves explicit game capabilities into a deterministic dependency plan.
    /// No assembly scanning or reflection is used.
    /// </summary>
    public static class ModuleCompositionResolver
    {
        private static readonly IReadOnlyDictionary<GameCapability, GameCapability[]> Dependencies =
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

        public static ModuleCompositionPlan Resolve(GameRequirements requirements)
        {
            ArgumentNullException.ThrowIfNull(requirements);

            var ordered = new List<GameCapability>();
            var states = new Dictionary<GameCapability, VisitState>();
            var path = new List<GameCapability>();

            foreach (var capability in requirements.Capabilities.OrderBy(static value => value))
                Visit(capability, states, path, ordered);

            return new ModuleCompositionPlan(ordered);
        }

        private static void Visit(
            GameCapability capability,
            Dictionary<GameCapability, VisitState> states,
            List<GameCapability> path,
            List<GameCapability> ordered)
        {
            if (states.TryGetValue(capability, out var state))
            {
                if (state == VisitState.Completed)
                    return;

                int cycleStart = path.IndexOf(capability);
                string cycle = string.Join(
                    " -> ",
                    path.Skip(cycleStart).Append(capability)
                );

                throw new InvalidOperationException(
                    $"Circular capability dependency detected: {cycle}"
                );
            }

            states[capability] = VisitState.Visiting;
            path.Add(capability);

            if (Dependencies.TryGetValue(capability, out var dependencies))
                foreach (var dependency in dependencies)
                    Visit(dependency, states, path, ordered);

            path.RemoveAt(path.Count - 1);
            states[capability] = VisitState.Completed;
            ordered.Add(capability);
        }

        private enum VisitState
        {
            Visiting,
            Completed
        }
    }
}
