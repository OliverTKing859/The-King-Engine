using TKingEngine.API.Core.Game;

namespace TKingEngine.Composition.Modules.Composition
{
    /// <summary>Deterministic, dependency-ordered capability plan for one composition.</summary>
    public sealed class ModuleCompositionPlan
    {
        private readonly IReadOnlyList<GameCapability> _capabilities;
        private readonly IReadOnlySet<GameCapability> _capabilitySet;

        internal ModuleCompositionPlan(IReadOnlyList<GameCapability> capabilities)
        {
            this._capabilities = capabilities;
            _capabilitySet = new HashSet<GameCapability>(capabilities);
        }

        public IReadOnlyList<GameCapability> Capabilities => _capabilities;

        public bool Requires(GameCapability capability)
            => _capabilitySet.Contains(capability);
    }
}
